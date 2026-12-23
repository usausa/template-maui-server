UPDATE
    Device
SET
    Name = /*@ Name */'',
    GroupName = /*@ GroupName */NULL,
    Note = /*@ Note */NULL,
    IsEnabled = /*@ IsEnabled */1
WHERE
    TerminalId = /*@ TerminalId */''
RETURNING
    *
