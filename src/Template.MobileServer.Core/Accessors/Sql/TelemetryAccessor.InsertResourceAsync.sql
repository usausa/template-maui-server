INSERT INTO Resource (
    Hash,
    ServiceInstanceId,
    ServiceVersion,
    AttributesJson,
    FirstSeenAt
) VALUES (
    /*@ Hash */'',
    /*@ ServiceInstanceId */'',
    /*@ ServiceVersion */'',
    /*@ AttributesJson */'',
    /*@ FirstSeenAt */0
)
RETURNING
    Id
