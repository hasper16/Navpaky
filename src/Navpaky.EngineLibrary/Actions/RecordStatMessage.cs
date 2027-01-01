using Navpaky.Core.Statistics;

namespace Navpaky.EngineLibrary.Actions {
  internal sealed record RecordStatMessage(StatCounter Counter, long? Duration) : ActionMessage;
}
