using System.Diagnostics.CodeAnalysis;

namespace Navpaky.Win32.Layouts {
  // Ends the reading of a Layout file at the first surprise.
  [SuppressMessage(
      "Major Code Smell",
      "S3871:Exception types should be \"public\"",
      Justification = "LayoutFile catches it; it never leaves the assembly.")]
  internal sealed class LayoutFileException : Exception {
    public LayoutFileException(LayoutFileProblem problem)
        : base(problem.ToString()) {
      Problem = problem;
    }

    public LayoutFileProblem Problem { get; }
  }
}
