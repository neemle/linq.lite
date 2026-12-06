C2 interpretation: Strict means the final rewritten consumer sources must contain no bound LINQ calls, query expressions or LINQ method groups; Soft retains unprovable operations. The imported props enable integration by default and the targets run only before compilation, not at restore. See docs/msbuild-integration.md for limitations and the consumer proof.

Spec interpretation: FR-042 requires unknown providers to fail Strict unless all possible compiled paths are proven; the tree fallback is available only through normal runtime calls, not as a Strict proof.
