namespace Navpaky.Win32.Store {
  // What Windows PowerShell's all-users package query printed and how it ended.
  internal readonly record struct AllUsersQueryResult(int ExitCode, string Output);
}
