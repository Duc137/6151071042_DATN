# api.py
from flask import Flask, request, jsonify
import os
import re
import base64
import numpy as np
import cv2
import onnxruntime as ort
from paddleocr import PaddleOCR

app = Flask(__name__)
cv2.setNumThreads(4)

# ========== ĐƯỜNG DẪN LƯU ==========
BASE_DIR = os.path.dirname(os.path.abspath(__file__))

REGISTER_DIR = r"D:\DATN\ParkingSystem\Assets\Registers"
EMBEDDING_DIR = r"D:\DATN\ParkingSystem\Assets\Embeddings"
SNAPSHOT_DIR = r"D:\DATN\ParkingSystem\Assets\Snapshots"

os.makedirs(REGISTER_DIR, exist_ok=True)
os.makedirs(EMBEDDING_DIR, exist_ok=True)
os.makedirs(SNAPSHOT_DIR, exist_ok=True)

# ========== MÔ HÌNH KHUÔN MẶT (GIỮ NGUYÊN) ==========
FACE_MODEL_PATH = os.path.join(BASE_DIR, "mobilefacenet.onnx")
if not os.path.exists(FACE_MODEL_PATH):
    raise FileNotFoundError(f"Không tìm thấy model: {FACE_MODEL_PATH}")

face_session = ort.InferenceSession(FACE_MODEL_PATH, providers=["CPUExecutionProvider"])

def get_face_embedding(img_bgr):
    img = cv2.resize(img_bgr, (112, 112))
    img = img[:, :, ::-1].transpose(2, 0, 1)  # BGR->RGB + CHW
    img = img.astype(np.float32) / 255.0
    img = (img - 0.5) / 0.5
    img = np.expand_dims(img, axis=0)
    inputs = {face_session.get_inputs()[0].name: img}
    embedding = face_session.run(None, inputs)[0]
    emb = embedding.flatten()
    norm = np.linalg.norm(emb) + 1e-12
    return emb / norm

def compare_embeddings(emb1, emb2, threshold=0.7):
    emb1 = np.asarray(emb1).flatten()
    emb2 = np.asarray(emb2).flatten()
    if emb1.shape != emb2.shape:
        # báo mismatch để user register lại
        raise ValueError(f"Embedding shape mismatch: query={emb1.shape}, saved={emb2.shape}")
    dist = float(np.linalg.norm(emb1 - emb2))
    return dist, dist < threshold

# ========== FACE DETECT: OPENCV DNN RES10 SSD (KHÔNG PHÁ ENV) ==========
FACE_PROTO = os.path.join(BASE_DIR, "deploy.prototxt")
FACE_MODEL = os.path.join(BASE_DIR, "res10_300x300_ssd_iter_140000.caffemodel")

face_net = None
if os.path.exists(FACE_PROTO) and os.path.exists(FACE_MODEL):
    face_net = cv2.dnn.readNetFromCaffe(FACE_PROTO, FACE_MODEL)
    face_net.setPreferableBackend(cv2.dnn.DNN_BACKEND_OPENCV)
    face_net.setPreferableTarget(cv2.dnn.DNN_TARGET_CPU)

def clamp_bbox_xyxy(x1, y1, x2, y2, W, H):
    x1 = max(0, int(x1)); y1 = max(0, int(y1))
    x2 = min(W, int(x2)); y2 = min(H, int(y2))
    if x2 <= x1 or y2 <= y1:
        return None
    return x1, y1, x2, y2

def variance_of_laplacian(gray):
    return cv2.Laplacian(gray, cv2.CV_64F).var()

def check_face_quality(face_bgr, min_size=80, min_blur=45.0, min_brightness=35):
    """
    Camera ngang mặt: ngưỡng blur có thể hạ nhẹ để đỡ fail.
    """
    if face_bgr is None or face_bgr.size == 0:
        return False, "empty"
    h, w = face_bgr.shape[:2]
    if min(h, w) < min_size:
        return False, "too_small"

    gray = cv2.cvtColor(face_bgr, cv2.COLOR_BGR2GRAY)
    blur = variance_of_laplacian(gray)
    if blur < min_blur:
        return False, "too_blurry"

    brightness = float(np.mean(gray))
    if brightness < min_brightness:
        return False, "too_dark"

    return True, "ok"

def detect_and_crop_face(img_bgr):
    """
    Trả về (face_img, bbox=[left, top, w, h]).
    """
    if img_bgr is None or img_bgr.size == 0:
        return None, None

    if face_net is None:
        # thiếu model face detector
        return None, None

    H, W = img_bgr.shape[:2]
    blob = cv2.dnn.blobFromImage(
        cv2.resize(img_bgr, (300, 300)),
        1.0,
        (300, 300),
        (104.0, 177.0, 123.0)
    )
    face_net.setInput(blob)
    dets = face_net.forward()

    best = None  # (score, x1,y1,x2,y2)
    for i in range(dets.shape[2]):
        conf = float(dets[0, 0, i, 2])
        if conf < 0.5:
            continue
        box = dets[0, 0, i, 3:7] * np.array([W, H, W, H])
        x1, y1, x2, y2 = box.astype(int)

        # clamp
        clamped = clamp_bbox_xyxy(x1, y1, x2, y2, W, H)
        if clamped is None:
            continue
        x1, y1, x2, y2 = clamped
        bw = x2 - x1
        bh = y2 - y1
        area = bw * bh

        score = conf + 1e-6 * area  # ưu tiên face to hơn khi conf gần nhau
        if best is None or score > best[0]:
            best = (score, x1, y1, x2, y2)

    if best is None:
        return None, None

    _, x1, y1, x2, y2 = best
    bw = x2 - x1
    bh = y2 - y1

    # nới margin để không cắt trán/cằm
    pad_x = int(bw * 0.18)
    pad_y = int(bh * 0.22)
    x1 -= pad_x
    y1 -= pad_y
    x2 += pad_x
    y2 += pad_y

    clamped = clamp_bbox_xyxy(x1, y1, x2, y2, W, H)
    if clamped is None:
        return None, None
    x1, y1, x2, y2 = clamped

    face_img = img_bgr[y1:y2, x1:x2]
    ok, _ = check_face_quality(face_img, min_size=80, min_blur=45.0, min_brightness=35)
    if not ok:
        return None, None

    bbox = [int(x1), int(y1), int(x2 - x1), int(y2 - y1)]
    return face_img, bbox

def bgr_to_base64_jpg(img_bgr, quality=85):
    if img_bgr is None or img_bgr.size == 0:
        return ""
    ok, buf = cv2.imencode(".jpg", img_bgr, [int(cv2.IMWRITE_JPEG_QUALITY), int(quality)])
    if not ok:
        return ""
    return base64.b64encode(buf.tobytes()).decode("utf-8")

# ========== LOAD YOLO & OCR (GIỮ PHẦN BIỂN SỐ ĐANG ỔN) ==========
cfg_path = os.path.join(BASE_DIR, "yolo\yolov8-tiny.cfg")
weights_path = os.path.join(BASE_DIR, "yolo\yolov8-tiny.weights")
names_path = os.path.join(BASE_DIR, "yolo\yolo.names")
if not all(os.path.exists(p) for p in [cfg_path, weights_path, names_path]):
    raise FileNotFoundError("Không tìm thấy file YOLO: cfg / weights / names")

net = cv2.dnn.readNet(weights_path, cfg_path)
net.setPreferableBackend(cv2.dnn.DNN_BACKEND_OPENCV)
net.setPreferableTarget(cv2.dnn.DNN_TARGET_CPU)

with open(names_path, "r", encoding="utf-8") as f:
    classes = [line.strip() for line in f.readlines()]

layer_names = net.getLayerNames()
output_layers = [layer_names[i - 1] for i in net.getUnconnectedOutLayers().flatten()]

ocr = PaddleOCR(
    lang="en",
    use_angle_cls=True,
    det=True,
    rec=True,
    show_log=False
)

# ====== Plate helpers (giữ như bản mới của bạn) ======
def clamp_bbox(x, y, bw, bh, w, h):
    x = max(0, int(x)); y = max(0, int(y))
    bw = int(bw); bh = int(bh)
    if bw <= 0 or bh <= 0:
        return 0, 0, 0, 0
    if x + bw > w:
        bw = w - x
    if y + bh > h:
        bh = h - y
    return x, y, max(0, bw), max(0, bh)

def crop_with_margin(img, bbox, pad=8):
    h, w = img.shape[:2]
    x, y, bw, bh = bbox
    x0 = max(0, x - pad); y0 = max(0, y - pad)
    x1 = min(w, x + bw + pad); y1 = min(h, y + bh + pad)
    if x1 <= x0 or y1 <= y0:
        return None
    return img[y0:y1, x0:x1]

def preprocess_plate_for_ocr(img):
    if img is None or img.size == 0:
        return img
    if img.dtype != np.uint8:
        img = np.clip(img, 0, 255).astype(np.uint8)

    h, w = img.shape[:2]
    scale = 2.0 if w < 220 else 1.4
    img = cv2.resize(img, None, fx=scale, fy=scale, interpolation=cv2.INTER_CUBIC)

    gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
    gray = cv2.bilateralFilter(gray, 11, 75, 75)

    clahe = cv2.createCLAHE(clipLimit=2.5, tileGridSize=(8, 8))
    gray = clahe.apply(gray)

    th = cv2.adaptiveThreshold(
        gray, 255,
        cv2.ADAPTIVE_THRESH_GAUSSIAN_C,
        cv2.THRESH_BINARY, 31, 9
    )
    return cv2.cvtColor(th, cv2.COLOR_GRAY2BGR)

def parse_plate_text(result):
    if not result or not result[0]:
        return ""
    lines = result[0]
    lines = sorted(lines, key=lambda x: (x[0][0][1], x[0][0][0]))
    parts = [line[1][0] for line in lines]
    text = "".join(parts).upper()
    text = text.replace(" ", "").replace("-", "").replace(".", "")
    return "".join(c for c in text if c.isalnum())

def normalize_vn_plate(raw: str) -> str:
    s = (raw or "").upper()
    return re.sub(r"[^A-Z0-9]", "", s)

def format_vn_plate_human(raw_norm: str) -> str:
    s = normalize_vn_plate(raw_norm)
    m = re.match(r"^(\d{2})([A-Z])(\d)(\d{5})$", s)
    if m:
        prov, letter, series, num5 = m.groups()
        return f"{prov}{letter}{series}-{num5[:3]}.{num5[3:]}"
    m = re.match(r"^(\d{2})([A-Z])(\d{2})(\d{5})$", s)
    if m:
        prov, letter, series2, num5 = m.groups()
        return f"{prov}{letter}{series2}-{num5[:3]}.{num5[3:]}"
    return s

def is_valid_vn_plate_norm(s: str) -> bool:
    s = normalize_vn_plate(s)
    return bool(re.match(r"^\d{2}[A-Z]\d\d{5}$", s) or re.match(r"^\d{2}[A-Z]\d{2}\d{5}$", s))

def suspicious_tail(norm: str) -> bool:
    s = normalize_vn_plate(norm)
    m = re.search(r"(\d{5})$", s)
    if not m:
        return True
    tail = m.group(1)
    bad = sum(c in "089" for c in tail)
    return bad >= 4

def ocr_plate_text(plate_bgr):
    result = ocr.ocr(plate_bgr)
    text = parse_plate_text(result)
    return normalize_vn_plate(text)

# ========== ĐĂNG KÝ KHUÔN MẶT ==========
@app.route('/register_face', methods=['POST'])
def register_face():
    if 'image' not in request.files or 'user_id' not in request.form:
        return jsonify({'error': 'Thiếu ảnh hoặc user_id'}), 400

    user_id = request.form['user_id'].strip()
    img = cv2.imdecode(np.frombuffer(request.files['image'].read(), np.uint8), cv2.IMREAD_COLOR)
    if img is None:
        return jsonify({'error': 'Ảnh không hợp lệ'}), 400

    face_img, bbox = detect_and_crop_face(img)
    if face_img is None:
        msg = "Không phát hiện được khuôn mặt"
        if face_net is None:
            msg += " (thiếu model DNN face)"
        return jsonify({'error': msg}), 400

    embedding = get_face_embedding(face_img)
    save_path = os.path.join(EMBEDDING_DIR, f"{user_id}.npy")
    np.save(save_path, embedding)

    face_crop_path = os.path.join(REGISTER_DIR, f"{user_id}.jpg")
    cv2.imwrite(face_crop_path, face_img)

    return jsonify({
        'status': 'success',
        'saved_embedding': save_path.replace("\\", "/"),
        'face_bbox': bbox,
        'face_crop_base64': bgr_to_base64_jpg(face_img)  # để UI hiện luôn
    })

# ========== NHẬN DIỆN BIỂN SỐ ==========
@app.route('/detect_license_plate', methods=['POST'])
def detect_license_plate():
    if 'image_license' not in request.files:
        return jsonify({'error': 'Thiếu ảnh biển số'}), 400

    img_license = cv2.imdecode(np.frombuffer(request.files['image_license'].read(), np.uint8), cv2.IMREAD_COLOR)
    if img_license is None:
        return jsonify({'error': 'Ảnh không hợp lệ'}), 400

    height, width = img_license.shape[:2]
    blob = cv2.dnn.blobFromImage(img_license, 0.00392, (416, 416), (0, 0, 0), True, crop=False)
    net.setInput(blob)
    outs = net.forward(output_layers)

    boxes, confidences = [], []
    for out in outs:
        for detection in out:
            scores = detection[5:]
            conf = scores[np.argmax(scores)]
            if conf > 0.5:
                cx = int(detection[0] * width)
                cy = int(detection[1] * height)
                bw = int(detection[2] * width)
                bh = int(detection[3] * height)
                x = int(cx - bw / 2)
                y = int(cy - bh / 2)
                boxes.append([x, y, bw, bh])
                confidences.append(float(conf))

    indices = cv2.dnn.NMSBoxes(boxes, confidences, 0.5, 0.4)

    text_norm, text_human, bbox = "", "", None
    if len(indices) > 0:
        best_idx = max(indices.flatten(), key=lambda i: confidences[i])
        x, y, bw, bh = boxes[best_idx]
        x, y, bw, bh = clamp_bbox(x, y, bw, bh, width, height)
        bbox = [x, y, bw, bh]

        plate = crop_with_margin(img_license, bbox, pad=8)
        if plate is not None and plate.size > 0:
            plate_pp = preprocess_plate_for_ocr(plate)
            text_norm = ocr_plate_text(plate_pp)

            if (not is_valid_vn_plate_norm(text_norm)) or suspicious_tail(text_norm):
                text_norm_2 = ocr_plate_text(plate)
                if is_valid_vn_plate_norm(text_norm_2) and (not suspicious_tail(text_norm_2)):
                    text_norm = text_norm_2

            if not is_valid_vn_plate_norm(text_norm):
                text_norm = "OCR_FAIL"
            text_human = format_vn_plate_human(text_norm) if text_norm != "OCR_FAIL" else "OCR_FAIL"

    return jsonify({
        'status': 'success',
        'license_plate': text_norm,
        'license_plate_human': text_human,
        'bbox': bbox
    })

# ========== XÁC MINH KHUÔN MẶT ==========
@app.route('/verify_face', methods=['POST'])
def verify_face():
    if 'image_face' not in request.files or 'user_id' not in request.form:
        return jsonify({'error': 'Thiếu ảnh khuôn mặt hoặc user_id'}), 400

    user_id = request.form['user_id'].strip()
    img_face = cv2.imdecode(np.frombuffer(request.files['image_face'].read(), np.uint8), cv2.IMREAD_COLOR)
    if img_face is None:
        return jsonify({'error': 'Ảnh không hợp lệ'}), 400

    face_img, bbox = detect_and_crop_face(img_face)
    if face_img is None:
        msg = "Không phát hiện được khuôn mặt"
        if face_net is None:
            msg += " (thiếu model DNN face)"
        return jsonify({'error': msg}), 400

    embedding_path = os.path.join(EMBEDDING_DIR, f"{user_id}.npy")
    if not os.path.exists(embedding_path):
        return jsonify({'error': 'Người dùng chưa đăng ký khuôn mặt'}), 404

    query_embedding = get_face_embedding(face_img)
    saved_embedding = np.load(embedding_path)

    try:
        dist, is_match = compare_embeddings(query_embedding, saved_embedding, threshold=0.7)
    except ValueError as ex:
        # mismatch 128 vs 512 -> yêu cầu register lại
        return jsonify({
            'error': 'EMBEDDING_SHAPE_MISMATCH',
            'message': str(ex) + " -> Hãy register_face lại user này.",
            'bbox': bbox,
            'face_crop_base64': bgr_to_base64_jpg(face_img)
        }), 400

    return jsonify({
        'status': 'success',
        'face_match': bool(is_match),
        'distance': round(float(dist), 4),
        'bbox': bbox,
        'face_crop_base64': bgr_to_base64_jpg(face_img)  # để UI hiện crop verify
    })

if __name__ == '__main__':
    print("API đang chạy tại http://localhost:5000")
    if face_net is None:
        print("⚠️ Thiếu model DNN face: deploy.prototxt / res10_300x300_ssd_iter_140000.caffemodel")
    app.run(debug=True, threaded=True)
