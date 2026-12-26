namespace LinqLite.Emit.Core;

// Why a terminal has no sink: what System.Linq does there cannot be asked of a forward driver that runs every stage.
internal enum SinkRefusal
{
    LastFromTheEnd,

    PositionBeforeSelects,
}
