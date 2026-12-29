INSERT INTO DeviceInfo (
    TerminalId,
    Manufacturer,
    Model,
    OsName,
    OsVersion,
    ServiceName,
    ServiceVersion,
    FirstReceivedAt,
    LastReceivedAt
) VALUES (
    /*@ TerminalId */'',
    /*@ Manufacturer */'',
    /*@ Model */'',
    /*@ OsName */'',
    /*@ OsVersion */'',
    /*@ ServiceName */'',
    /*@ ServiceVersion */'',
    /*@ FirstReceivedAt */0,
    /*@ LastReceivedAt */0
)
ON CONFLICT (TerminalId) DO UPDATE SET
    Manufacturer = excluded.Manufacturer,
    Model = excluded.Model,
    OsName = excluded.OsName,
    OsVersion = excluded.OsVersion,
    ServiceName = excluded.ServiceName,
    ServiceVersion = excluded.ServiceVersion,
    LastReceivedAt = excluded.LastReceivedAt
