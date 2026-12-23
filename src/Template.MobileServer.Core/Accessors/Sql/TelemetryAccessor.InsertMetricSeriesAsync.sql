INSERT INTO MetricSeries (
    Name,
    ScopeName,
    Unit,
    Kind,
    Temporality,
    IsMonotonic,
    AttributesJson
) VALUES (
    /*@ Name */'',
    /*@ ScopeName */'',
    /*@ Unit */'',
    /*@ Kind */'Gauge',
    /*@ Temporality */'Unspecified',
    /*@ IsMonotonic */0,
    /*@ AttributesJson */''
)
RETURNING
    Id
