namespace LinqLite.Emit.Core;

// Why a terminal has no sink: what System.Linq does there cannot be asked of a forward driver that runs every stage.
internal enum SinkRefusal
{
    // Behind a Where it tests from the end and behind Selects alone it maps the last element only.
    LastFromTheEnd,

    // It runs the Selects behind the last Where only for the element at the position.
    PositionBeforeSelects,
}
