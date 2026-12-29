SELECT
    *
FROM
    Trace
WHERE
    StartTimeUnixNano >= /*@ since */0
/*% if (errorOnly) { */
    AND ErrorCount > 0
/*% } */
/*% if (IsNotNull(name)) { */
    AND RootName LIKE /*@ name */'' ESCAPE '\'
/*% } */
ORDER BY
    StartTimeUnixNano DESC
LIMIT
    /*@ limit */100
