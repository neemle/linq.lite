// One chain at one call site. Its first lambda enters the meter, and the meter enters the call site again.
sealed record Row(string Name, Func<int> Call);
