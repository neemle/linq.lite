# ADR-002: allocation and provider boundaries (proposed)

References: specification §§6, 17, 22.1–22.2, ADR-004/005/009/010 in §23.2.

Classify the specific array kernel as ZeroInfrastructure on the measured warm success path, and record ColdInitialization separately as unmeasured. Baseline LINQ has infrastructure allocations; exceptions are exceptional allocations, not part of the measurement. Other input, runtime, cold and external allocations are not characterized.

An unknown IQueryable provider is never replaced: the fixture's original `Queryable` calls execute in Soft and throw the provider's original exception. Strict rejects. An explicit typed-plan function demonstrates a typed parameter and direct execution without creating an expression tree, but it is not an IQueryable provider, not a provider adapter, and does not establish transparent provider compilation. A real provider and a transformed standard IQueryable path remain open. No claims are made for other providers or versions.
