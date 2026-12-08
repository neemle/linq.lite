// The evidence port of docs/design-stage-composition.md, 2.3.
namespace Neemle.LinqLite.Core.Ports;

/// <summary>The port the core reports through: one <see cref="SiteEvidence"/> per site. The adapter is the report writer of the rewrite host; a test passes a list.</summary>
public interface IEvidenceSink
{
    void Record(SiteEvidence evidence);
}
