-- X4_DataExporterWPF/Export/ の各クラスにある CREATE TABLE 文の写し．
-- エクスポーターの表の形を変えたら，ここも合わせる．

-- CommonExporter.cs
CREATE TABLE IF NOT EXISTS Common
(
    Item    TEXT    NOT NULL PRIMARY KEY,
    Value   INTEGER
) WITHOUT ROWID;

-- EffectExporter.cs
CREATE TABLE IF NOT EXISTS Effect
(
    EffectID    TEXT    NOT NULL PRIMARY KEY,
    Name        TEXT    NOT NULL
) WITHOUT ROWID;

-- EngineExporter.cs
CREATE TABLE IF NOT EXISTS Engine
(
    EquipmentID         TEXT    NOT NULL PRIMARY KEY,
    ForwardThrust       REAL    NOT NULL,
    ReverseThrust       REAL    NOT NULL,
    BoostThrust         REAL    NOT NULL,
    BoostDuration       REAL    NOT NULL,
    BoostReleaseTime    REAL    NOT NULL,
    TravelThrust        REAL    NOT NULL,
    TravelReleaseTime   REAL    NOT NULL,
    FOREIGN KEY (EquipmentID)   REFERENCES Equipment(EquipmentID)
) WITHOUT ROWID;

-- EquipmentExporter.cs
CREATE TABLE IF NOT EXISTS Equipment
(
    EquipmentID     TEXT    NOT NULL PRIMARY KEY,
    MacroName       TEXT    NOT NULL,
    EquipmentTypeID TEXT    NOT NULL,
    Hull            INTEGER NOT NULL,
    HullIntegrated  BOOLEAN NOT NULL,
    Mk              INTEGER NOT NULL,
    MakerRace       TEXT,
    Thumbnail       BLOB,
    FOREIGN KEY (EquipmentID)       REFERENCES Ware(WareID),
    FOREIGN KEY (EquipmentTypeID)   REFERENCES EquipmentType(EquipmentTypeID),
    FOREIGN KEY (MakerRace)         REFERENCES Race(RaceID)
) WITHOUT ROWID;

-- EquipmentExporter.cs
CREATE TABLE IF NOT EXISTS EquipmentTag
(
    EquipmentID     TEXT    NOT NULL,
    Tag             TEXT    NOT NULL,
    FOREIGN KEY (EquipmentID)       REFERENCES Equipment(EquipmentID)
);

-- EquipmentTypeExporter.cs
CREATE TABLE IF NOT EXISTS EquipmentType
(
    EquipmentTypeID TEXT    NOT NULL PRIMARY KEY,
    Name            TEXT    NOT NULL
) WITHOUT ROWID;

-- FactionExporter.cs
CREATE TABLE IF NOT EXISTS Faction
(
    FactionID   TEXT    NOT NULL PRIMARY KEY,
    Name        TEXT    NOT NULL,
    RaceID      TEXT    NOT NULL,
    ShortName   TEXT    NOT NULL,
    Description TEXT    NOT NULL,
    Color       INTEGER,
    Icon        BLOB,
    FOREIGN KEY (RaceID)   REFERENCES Race(RaceID)
) WITHOUT ROWID;

-- MapExporter.cs
CREATE TABLE IF NOT EXISTS Map
(
    Macro       TEXT    NOT NULL PRIMARY KEY,
    Name        TEXT    NOT NULL,
    Description TEXT    NOT NULL
);

-- ModuleExporter.cs
CREATE TABLE IF NOT EXISTS Module
(
    ModuleID        TEXT    NOT NULL PRIMARY KEY,
    ModuleTypeID    TEXT    NOT NULL,
    Macro           TEXT    NOT NULL,
    MaxWorkers      INTEGER NOT NULL,
    WorkersCapacity INTEGER NOT NULL,
    NoBlueprint     BOOLEAN NOT NULL,
    Thumbnail       BLOB,
    FOREIGN KEY (ModuleTypeID)  REFERENCES ModuleType(ModuleTypeID)
) WITHOUT ROWID;

-- ModuleProductExporter.cs
CREATE TABLE IF NOT EXISTS ModuleProduct
(
    ModuleID    TEXT    NOT NULL,
    WareID      TEXT    NOT NULL,
    Method      TEXT    NOT NULL,
    Amount      INTEGER,
    PRIMARY KEY (ModuleID, WareID, Method),
    FOREIGN KEY (ModuleID)  REFERENCES Module(ModuleID),
    FOREIGN KEY (WareID)    REFERENCES Ware(WareID)
)WITHOUT ROWID;

-- ModuleStorageExporter.cs
CREATE TABLE IF NOT EXISTS ModuleStorage
(
    ModuleID        TEXT    NOT NULL PRIMARY KEY,
    Amount          INTEGER NOT NULL,
    FOREIGN KEY (ModuleID)  REFERENCES Module(ModuleID)
) WITHOUT ROWID;

-- ModuleStorageExporter.cs
CREATE TABLE IF NOT EXISTS ModuleStorageType
(
    ModuleID        TEXT    NOT NULL,
    TransportTypeID TEXT    NOT NULL,
    PRIMARY KEY (ModuleID, TransportTypeID),
    FOREIGN KEY (ModuleID)          REFERENCES Module(ModuleID),
    FOREIGN KEY (TransportTypeID)   REFERENCES TransportType(TransportTypeID)
) WITHOUT ROWID;

-- ModuleTypeExporter.cs
CREATE TABLE IF NOT EXISTS ModuleType
(
    ModuleTypeID    TEXT    NOT NULL PRIMARY KEY,
    Name            TEXT    NOT NULL
) WITHOUT ROWID;

-- PurposeExporter.cs
CREATE TABLE IF NOT EXISTS Purpose
(
    PurposeID   TEXT    NOT NULL PRIMARY KEY,
    Name        TEXT    NOT NULL
) WITHOUT ROWID;

-- RaceExporter.cs
CREATE TABLE IF NOT EXISTS Race
(
    RaceID      TEXT    NOT NULL PRIMARY KEY,
    Name        TEXT    NOT NULL,
    ShortName   TEXT    NOT NULL,
    Description TEXT    NOT NULL,
    Icon        BLOB
) WITHOUT ROWID;

-- ShieldExporter.cs
CREATE TABLE IF NOT EXISTS Shield
(
    EquipmentID     TEXT    NOT NULL PRIMARY KEY,
    Capacity        INTEGER NOT NULL,
    RechargeRate    INTEGER NOT NULL,
    RechargeDelay   REAL    NOT NULL,
    FOREIGN KEY (EquipmentID)   REFERENCES Equipment(EquipmentID)
) WITHOUT ROWID;

-- ShipExporter.cs
CREATE TABLE IF NOT EXISTS Ship
(
    ShipID          TEXT    NOT NULL PRIMARY KEY,
    ShipTypeID      TEXT    NOT NULL,
    Macro           TEXT    NOT NULL,
    SizeID          TEXT    NOT NULL,
    Mass            REAL    NOT NULL,
    DragForward     REAL    NOT NULL,
    DragReverse     REAL    NOT NULL,
    DragHorizontal  REAL    NOT NULL,
    DragVertical    REAL    NOT NULL,
    DragPitch       REAL    NOT NULL,
    DragYaw         REAL    NOT NULL,
    DragRoll        REAL    NOT NULL,
    InertiaPitch    REAL    NOT NULL,
    InertiaYaw      REAL    NOT NULL,
    InertiaRoll     REAL    NOT NULL,
    Hull            INTEGER NOT NULL,
    People          INTEGER NOT NULL,
    MissileStorage  INTEGER NOT NULL,
    DroneStorage    INTEGER NOT NULL,
    CargoSize       INTEGER NOT NULL,
    Thumbnail       BLOB,
    FOREIGN KEY (ShipID)        REFERENCES Ware(WareID),
    FOREIGN KEY (ShipTypeID)    REFERENCES ShipType(ShipTypeID),
    FOREIGN KEY (SizeID)        REFERENCES Size(SizeID)
) WITHOUT ROWID;

-- ShipHangerExporter.cs
CREATE TABLE IF NOT EXISTS ShipHanger
(
    ShipID      TEXT    NOT NULL,
    SizeID      TEXT    NOT NULL,
    Count       INTEGER NOT NULL,
    Capacity    INTEGER NOT NULL,
    PRIMARY KEY (ShipID, SizeID),
    FOREIGN KEY (ShipID)    REFERENCES Ship(ShipID),
    FOREIGN KEY (SizeID)    REFERENCES Size(SizeID)
) WITHOUT ROWID;

-- ShipLoadoutExporter.cs
CREATE TABLE IF NOT EXISTS ShipLoadout
(
    ShipID      TEXT    NOT NULL,
    LoadoutID   TEXT    NOT NULL,
    MacroName   TEXT    NOT NULL,
    GroupName   TEXT    NOT NULL,
    Count       INTEGER NOT NULL
);

-- ShipPurposeExporter.cs
CREATE TABLE IF NOT EXISTS ShipPurpose
(
    ShipID          TEXT    NOT NULL,
    Type            TEXT    NOT NULL,
    PurposeID       TEXT    NOT NULL,
    PRIMARY KEY (ShipID, Type),
    FOREIGN KEY (ShipID)    REFERENCES Ship(ShipID),
    FOREIGN KEY (PurposeID) REFERENCES Purpose(PurposeID)
) WITHOUT ROWID;

-- ShipTransportTypeExporter.cs
CREATE TABLE IF NOT EXISTS ShipTransportType
(
    ShipID          TEXT    NOT NULL,
    TransportTypeID TEXT    NOT NULL,
    FOREIGN KEY (ShipID)            REFERENCES Ship(ShipID),
    FOREIGN KEY (TransportTypeID)   REFERENCES TransportType(TransportTypeID)
);

-- ShipTypeExporter.cs
CREATE TABLE IF NOT EXISTS ShipType
(
    ShipTypeID  TEXT    NOT NULL PRIMARY KEY,
    Name        TEXT    NOT NULL,
    Description TEXT    NOT NULL
) WITHOUT ROWID;

-- SizeExporter.cs
CREATE TABLE IF NOT EXISTS Size
(
    SizeID  TEXT    NOT NULL PRIMARY KEY,
    Name    TEXT    NOT NULL
) WITHOUT ROWID;

-- ThrusterExporter.cs
CREATE TABLE IF NOT EXISTS Thruster
(
    EquipmentID     TEXT    NOT NULL PRIMARY KEY,
    ThrustStrafe    REAL    NOT NULL,
    ThrustPitch     REAL    NOT NULL,
    ThrustYaw       REAL    NOT NULL,
    ThrustRoll      REAL    NOT NULL,
    AngularRoll     REAL    NOT NULL,
    AngularPitch    REAL    NOT NULL,
    FOREIGN KEY (EquipmentID)   REFERENCES Equipment(EquipmentID)
) WITHOUT ROWID;

-- TransportTypeExporter.cs
CREATE TABLE IF NOT EXISTS TransportType
(
    TransportTypeID TEXT    NOT NULL PRIMARY KEY,
    Name            TEXT    NOT NULL
) WITHOUT ROWID;

-- WareEffectExporter.cs
CREATE TABLE IF NOT EXISTS WareEffect
(
    WareID      TEXT    NOT NULL,
    Method      TEXT    NOT NULL,
    EffectID    TEXT    NOT NULL,
    Product     REAL    NOT NULL,
    PRIMARY KEY (WareID, Method, EffectID),
    FOREIGN KEY (WareID)    REFERENCES Ware(WareID),
    FOREIGN KEY (EffectID)  REFERENCES Effect(EffectID)
) WITHOUT ROWID;

-- WareEquipmentExporter.cs
CREATE TABLE IF NOT EXISTS WareEquipment
(
    WareID          TEXT    NOT NULL,
    GroupName       TEXT    NOT NULL,
    ConnectionName  TEXT    NOT NULL,
    EquipmentTypeID TEXT    NOT NULL,
    PRIMARY KEY (WareID, ConnectionName, GroupName),
    FOREIGN KEY (WareID)            REFERENCES Ware(WareID),
    FOREIGN KEY (EquipmentTypeID)   REFERENCES EquipmentType(EquipmentTypeID)
) WITHOUT ROWID;

-- WareEquipmentExporter.cs
CREATE TABLE IF NOT EXISTS WareEquipmentTag
(
    WareID          TEXT    NOT NULL,
    ConnectionName  TEXT    NOT NULL,
    Tag             TEXT    NOT NULL,
    FOREIGN KEY (WareID)            REFERENCES Ware(WareID),
    FOREIGN KEY (ConnectionName)    REFERENCES WareEquipment(ConnectionName)
);

-- WareExporter.cs
CREATE TABLE IF NOT EXISTS Ware
(
    WareID          TEXT    NOT NULL PRIMARY KEY,
    WareGroupID     TEXT,
    TransportTypeID TEXT,
    Name            TEXT    NOT NULL,
    Description     TEXT    NOT NULL,
    Volume          INTEGER NOT NULL,
    MinPrice        INTEGER NOT NULL,
    AvgPrice        INTEGER NOT NULL,
    MaxPrice        INTEGER NOT NULL,
    FOREIGN KEY (WareGroupID)       REFERENCES WareGroup(WareGroupID),
    FOREIGN KEY (TransportTypeID)   REFERENCES TransportType(TransportTypeID)
) WITHOUT ROWID;

-- WareGroupExporter.cs
CREATE TABLE IF NOT EXISTS WareGroup
(
    WareGroupID TEXT    NOT NULL PRIMARY KEY,
    Name        TEXT    NOT NULL,
    Tier        INTEGER NOT NULL
) WITHOUT ROWID;

-- WareOwnerExporter.cs
CREATE TABLE IF NOT EXISTS WareOwner
(
    WareID      TEXT    NOT NULL,
    FactionID   TEXT    NOT NULL,
    PRIMARY KEY (WareID, FactionID),
    FOREIGN KEY (WareID)  REFERENCES Ware(WareID),
    FOREIGN KEY (FactionID) REFERENCES Faction(FactionID)
) WITHOUT ROWID;

-- WareProductionExporter.cs
CREATE TABLE IF NOT EXISTS WareProduction
(
    WareID  TEXT    NOT NULL,
    Method  TEXT    NOT NULL,
    Name    TEXT    NOT NULL,
    Amount  INTEGER NOT NULL,
    Time    REAL    NOT NULL,
    PRIMARY KEY (WareID, Method),
    FOREIGN KEY (WareID)   REFERENCES Ware(WareID)
) WITHOUT ROWID;

-- WareResourceExporter.cs
CREATE TABLE IF NOT EXISTS WareResource
(
    WareID      TEXT    NOT NULL,
    Method      TEXT    NOT NULL,
    NeedWareID  TEXT    NOT NULL,
    Amount      INTEGER NOT NULL,
    PRIMARY KEY (WareID, Method, NeedWareID),
    FOREIGN KEY (WareID)        REFERENCES Ware(WareID),
    FOREIGN KEY (NeedWareID)    REFERENCES Ware(WareID)
) WITHOUT ROWID;

-- WareTagsExporter.cs
CREATE TABLE IF NOT EXISTS WareTags
(
    WareID  TEXT    NOT NULL,
    Tag     TEXT    NOT NULL,
    PRIMARY KEY (WareID, Tag),
    FOREIGN KEY (WareID)   REFERENCES Ware(WareID)
) WITHOUT ROWID;
