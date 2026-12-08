// The front lives in src/Roslyn (docs/design-stage-composition.md, 2.1); the rewrite host reads its classifiers, its operand policy and its lambda inliner from there. The static imports keep the planner's calls as they were written.
global using Neemle.LinqLite.Roslyn;
global using static Neemle.LinqLite.Roslyn.OperandPolicy;
global using static Neemle.LinqLite.Roslyn.SourceClassifier;
