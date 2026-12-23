SELECT
    COUNT(*)
FROM
    Data
WHERE
    1 = 1
/*% if (IsNotNull(name)) { */
    AND Name LIKE /*@ name */'' ESCAPE '\'
/*% } */
