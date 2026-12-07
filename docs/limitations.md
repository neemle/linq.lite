# Limitations

## Concrete type of an escaping deferred query (section 15.2 deviation, accepted)

The concrete type of a deferred query that escapes a method is not guaranteed to match the internal .NET iterator type; interfaces and behaviour are the same.

A query that is consumed inside the method that builds it is compiled to a loop. A deferred query that is returned, stored or passed on is still an `IEnumerable<T>` (or `IOrderedEnumerable<T>`, `IQueryable<T>` and so on) with the same elements, laziness, exceptions and ordering as the plain System.Linq result, but `GetType()` of the object, and any cast to an internal BCL iterator type (which is not public API), may differ.

Status: the deviation from section 15.2 of the specification was accepted by the user (decision 6ed36013, recorded on LINQ-21); the bounds B1 to B4 of that decision stay in force. No code change belongs to this record.
