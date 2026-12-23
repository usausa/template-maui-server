INSERT INTO MetricPoint (
    SeriesId,
    TimeUnixNano,
    StartTimeUnixNano,
    Value,
    Count,
    Sum,
    Min,
    Max,
    Detail
) VALUES (
    /*@ SeriesId */0,
    /*@ TimeUnixNano */0,
    /*@ StartTimeUnixNano */0,
    /*@ Value */NULL,
    /*@ Count */NULL,
    /*@ Sum */NULL,
    /*@ Min */NULL,
    /*@ Max */NULL,
    /*@ Detail */NULL
)
ON CONFLICT (SeriesId, TimeUnixNano) DO NOTHING
