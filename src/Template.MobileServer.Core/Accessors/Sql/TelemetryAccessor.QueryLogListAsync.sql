SELECT
    *
FROM
    Log
WHERE
    TimeUnixNano >= /*@ since */0
    AND SeverityNumber >= /*@ severity */0
/*% if (IsNotNull(body)) { */
    AND Body LIKE /*@ body */'' ESCAPE '\'
/*% } */
/*% if (IsNotEmpty(traceId)) { */
    AND TraceId = /*@ traceId */''
/*% } */
/*% if (IsNotNull(beforeTime)) { */
    AND (TimeUnixNano < /*@ beforeTime */0 OR (TimeUnixNano = /*@ beforeTime */0 AND Id < /*@ beforeId */0))
/*% } */
ORDER BY
    TimeUnixNano DESC,
    Id DESC
LIMIT
    /*@ limit */100
