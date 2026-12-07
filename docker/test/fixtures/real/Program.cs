// Offline positive control: a console program that writes its own TRX and prints a VSTest-shaped summary line. It is not a test-framework run.
using System;
using System.IO;

if (2 + 2 != 4) throw new Exception("Arithmetic test failed");
Directory.CreateDirectory(args[0]);
File.WriteAllText(Path.Combine(args[0], "real.trx"), "<TestRun><Results><UnitTestResult testName=\"arithmetic\" outcome=\"Passed\" /></Results><TestDefinitions><UnitTest storage=\"real.dll\" /></TestDefinitions><ResultSummary outcome=\"Completed\"><Counters executed=\"1\" passed=\"1\" failed=\"0\" /></ResultSummary></TestRun>");
Console.WriteLine("Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1");
