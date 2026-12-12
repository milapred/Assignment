using System;
using System.IO;
using System.Linq;

namespace Assignment.UITests.Infrastructure
{
    // Pronalazi Assignment.exe: iz ASSIGNMENT_EXE promenljive ili iz bin foldera projekta Assignment
    internal static class AppLocator
    {
        public const string ExecutablePathVariable = "ASSIGNMENT_EXE";

#if DEBUG
        private const string BuildConfiguration = "Debug";
#else
        private const string BuildConfiguration = "Release";
#endif

        public static string FindExecutable()
        {
            var fromEnvironment = Environment.GetEnvironmentVariable(ExecutablePathVariable);
            if (!string.IsNullOrWhiteSpace(fromEnvironment))
            {
                if (!File.Exists(fromEnvironment))
                    throw new FileNotFoundException($"{ExecutablePathVariable} points to a missing file.", fromEnvironment);
                return Path.GetFullPath(fromEnvironment);
            }

            var solutionDirectory = FindSolutionDirectory();
            var candidates = new[] { BuildConfiguration, "Debug", "Release" }
                .Distinct()
                .Select(config => Path.Combine(solutionDirectory, "Assignment", "bin", config, "Assignment.exe"))
                .ToList();

            var executable = candidates.FirstOrDefault(File.Exists);
            if (executable == null)
            {
                throw new FileNotFoundException(
                    "Assignment.exe not found. Build the Assignment project first. Looked in: " + string.Join("; ", candidates));
            }
            return executable;
        }

        private static string FindSolutionDirectory()
        {
            var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Assignment.sln")))
            {
                directory = directory.Parent;
            }

            if (directory == null)
                throw new DirectoryNotFoundException(
                    $"Assignment.sln not found above {AppDomain.CurrentDomain.BaseDirectory}. Set {ExecutablePathVariable} instead.");

            return directory.FullName;
        }
    }
}
 