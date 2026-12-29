SELECT
    *
FROM
    Data
WHERE
    1 = 1
/*% if (IsNotNull(name)) { */
    AND Name LIKE /*@ name */'' ESCAPE '\'
/*% } */
ORDER BY
/*% if (desc) { */
    /*# sort */Id DESC
/*% } else { */
    /*# sort */Id
/*% } */
LIMIT
    /*@ limit */20
OFFSET
    /*@ offset */0
