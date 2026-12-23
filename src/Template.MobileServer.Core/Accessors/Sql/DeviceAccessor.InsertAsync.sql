INSERT INTO Device (
    TerminalId,
    Name,
    GroupName,
    Note,
    IsEnabled,
    RegisteredAt
) VALUES (
    /*@ TerminalId */'',
    /*@ Name */'',
    /*@ GroupName */NULL,
    /*@ Note */NULL,
    /*@ IsEnabled */1,
    /*@ RegisteredAt */''
)
ON CONFLICT (TerminalId) DO NOTHING
