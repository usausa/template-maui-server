INSERT INTO Span (
    TraceId,
    SpanId,
    ParentSpanId,
    Name,
    Kind,
    StartTimeUnixNano,
    EndTimeUnixNano,
    StatusCode,
    StatusMessage,
    ScopeName,
    ResourceId,
    AttributesJson,
    EventsJson,
    LinksJson,
    Type
) VALUES (
    /*@ TraceId */'',
    /*@ SpanId */'',
    /*@ ParentSpanId */'',
    /*@ Name */'',
    /*@ Kind */'Internal',
    /*@ StartTimeUnixNano */0,
    /*@ EndTimeUnixNano */0,
    /*@ StatusCode */'Unset',
    /*@ StatusMessage */'',
    /*@ ScopeName */'',
    /*@ ResourceId */0,
    /*@ AttributesJson */'',
    /*@ EventsJson */NULL,
    /*@ LinksJson */NULL,
    /*@ Type */''
)
ON CONFLICT (TraceId, SpanId) DO NOTHING
