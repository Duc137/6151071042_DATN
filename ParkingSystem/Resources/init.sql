CREATE TABLE "EntryExitLogs" (
	"Id"	INTEGER,
	"CardId"	INTEGER NOT NULL,
	"VehicleId"	INTEGER,
	"EntryTime"	TEXT,
	"ExitTime"	TEXT,
	"FeeCharged"	INTEGER,
	"HandledByUserId"	INTEGER,
	"CameraSnapshotPath"	TEXT,
	"IsOvernight"	INTEGER DEFAULT 0,
	"EntryPlate"	TEXT,
	"ExitPlate"	TEXT,
	PRIMARY KEY("Id" AUTOINCREMENT),
	FOREIGN KEY("CardId") REFERENCES "RFIDCards"("Id"),
	FOREIGN KEY("HandledByUserId") REFERENCES "Users"("Id"),
	FOREIGN KEY("VehicleId") REFERENCES "Vehicles"("Id")
);
CREATE TABLE "ParkingFees" (
	"Id"	INTEGER,
	"VehicleTypeId"	INTEGER NOT NULL,
	"DailyFee"	INTEGER NOT NULL,
	"OvernightFee"	INTEGER NOT NULL,
	"MonthlyCardFee"	INTEGER NOT NULL,
	"MonthlyCardRenewalFee"	INTEGER NOT NULL,
	"CreatedAt"	TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
	"LostCardFee"	INTEGER,
	PRIMARY KEY("Id" AUTOINCREMENT),
	FOREIGN KEY("VehicleTypeId") REFERENCES "VehicleTypes"("Id")
);
CREATE TABLE "PaymentLogs" (
	"Id"	INTEGER,
	"LogTime"	TEXT,
	"Username"	TEXT,
	"CardId"	INTEGER,
	"VehicleId"	INTEGER,
	"FeeType"	TEXT,
	"Amount"	INTEGER,
	"Note"	TEXT,
	PRIMARY KEY("Id" AUTOINCREMENT)
);
CREATE TABLE "RFIDCards" (
	"Id"	INTEGER,
	"CardCode"	TEXT NOT NULL UNIQUE,
	"CardType"	TEXT NOT NULL DEFAULT 'Daily', --Có 2 lại thẻ: MOnthly và Daily
	"IsAssigned"	INTEGER DEFAULT 0,
	"AssignedToVehicleId"	INTEGER,
	"StartDate"	TEXT,
	"ExpiryDate"	TEXT,
	"IsActive"	INTEGER DEFAULT 1,
	PRIMARY KEY("Id" AUTOINCREMENT),
	FOREIGN KEY("AssignedToVehicleId") REFERENCES "Vehicles"("Id")
);
CREATE TABLE "SystemLogs" (
	"Id"	INTEGER,
	"LogTime"	TEXT DEFAULT CURRENT_TIMESTAMP,
	"Username"	TEXT,
	"Action"	TEXT,
	"Details"	TEXT,
	PRIMARY KEY("Id" AUTOINCREMENT)
);
CREATE TABLE "UserRoles" (
	"Id"	INTEGER,
	"RoleName"	TEXT NOT NULL UNIQUE,
	PRIMARY KEY("Id" AUTOINCREMENT)
);
CREATE TABLE "Users" (
	"Id"	INTEGER,
	"Username"	TEXT NOT NULL UNIQUE,
	"PasswordHash"	TEXT NOT NULL,
	"DisplayName"	TEXT,
	"RoleId"	INTEGER NOT NULL,
	"IsActive"	INTEGER DEFAULT 1,
	PRIMARY KEY("Id" AUTOINCREMENT),
	FOREIGN KEY("RoleId") REFERENCES "UserRoles"("Id")
);
CREATE TABLE "VehicleTypes" (
	"Id"	INTEGER,
	"TypeName"	TEXT NOT NULL UNIQUE,
	PRIMARY KEY("Id" AUTOINCREMENT)
);
CREATE TABLE "Vehicles" (  --Chứa thông tin xe và khách hàng thẻ tháng.
	"Id"	INTEGER,
	"LicensePlate"	TEXT NOT NULL UNIQUE,
	"OwnerName"	TEXT NOT NULL,
	"Address"	TEXT,
	"Phone"	TEXT,
	"IdentityNumber"	TEXT,
	"VehicleTypeId"	INTEGER NOT NULL,
	"CreatedAt"	TEXT DEFAULT CURRENT_TIMESTAMP,
	"EmbeddingPath"	TEXT,
	"RegisterPath"	TEXT,
	PRIMARY KEY("Id" AUTOINCREMENT),
	FOREIGN KEY("VehicleTypeId") REFERENCES "VehicleTypes"("Id")
);