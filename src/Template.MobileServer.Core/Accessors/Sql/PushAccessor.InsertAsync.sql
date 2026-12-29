INSERT INTO PushMessage (
    TerminalId,
    Title,
    Body,
    CreatedAt
)
SELECT
    TerminalId,
    /*@ title */'',
    /*@ body */'',
    /*@ createdAt */''
FROM
    Device
WHERE
    IsEnabled = 1
/*% if (IsNotNull(terminalId)) { */
    AND TerminalId = /*@ terminalId */''
/*% } */
ORDER BY
    TerminalId
RETURNING
    *
