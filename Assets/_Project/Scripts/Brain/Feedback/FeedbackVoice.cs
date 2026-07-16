using System;
using Guishan.Brain.Translation;

namespace Guishan.Brain.Feedback
{
    /// <summary>
    /// Hygiene B / 旷野：Feedback 崩溃话术主语分流。
    /// 受控玩家 → 天道旁白（产品向，非匿名危机 LogError）；NPC → 既有节拍/开发警报。
    /// Console 非玩家通道；本分流主要服务开发 Play 清静 + 语义诚实。
    /// </summary>
    public static class FeedbackVoice
    {
        public static string ResolveControlledPlayerId()
        {
            var router = PlayerCommandRouter.Instance;
            if (router != null && !string.IsNullOrEmpty(router.PlayerId))
            {
                return router.PlayerId;
            }

            return "player";
        }

        public static bool IsControlledPlayer(string actorId)
        {
            if (string.IsNullOrEmpty(actorId))
            {
                return false;
            }

            return string.Equals(actorId, ResolveControlledPlayerId(), StringComparison.Ordinal);
        }

        /// <summary>玩家崩溃告警走天道旁白；NPC 仍走原 LogError 危机通道。</summary>
        public static bool UseHeavenlyDaoNarration(string actorId) => IsControlledPlayer(actorId);
    }
}
