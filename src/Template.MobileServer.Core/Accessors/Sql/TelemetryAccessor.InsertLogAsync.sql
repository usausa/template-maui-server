INSERT INTO Log (
    TimeUnixNano,
    ObservedTimeUnixNano,
    SeverityNumber,
    SeverityText,
    EventName,
    Body,
    TraceId,
    SpanId,
    ScopeName,
    ResourceId,
    AttributesJson,
    Hash
) VALUES (
    /*@ TimeUnixNano */0,
    /*@ ObservedTimeUnixNano */0,
    /*@ SeverityNumber */0,
    /*@ SeverityText */'',
    /*@ EventName */'',
    /*@ Body */'',
    /*@ TraceId */'',
    /*@ SpanId */'',
    /*@ ScopeName */'',
    /*@ ResourceId */0,
    /*@ AttributesJson */'',
    /*@ Hash */0
)
ON CONFLICT (TimeUnixNano, Hash) DO NOTHING
RETURNING
    Id
