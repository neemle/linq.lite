using System.Globalization;

// The bytes this process allocated before its first statement. The sites are compiled in and run only on request.
var allocated = GC.GetTotalAllocatedBytes(true);
Console.WriteLine("startup " + allocated.ToString(CultureInfo.InvariantCulture));
return args.Length == 0 ? 0 : Sites.Run([args.Length, 1, 2, 3]);
