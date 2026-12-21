using System;
using System.Collections.Generic;

namespace Perfume.Core
{
    /// <summary>管理一关的完整局面与历史，含本局星星拾取；不承担输入、动画、货币存档或图鉴。</summary>
    public sealed class GameSession
    {
        private readonly Stack<LevelState> history = new Stack<LevelState>();

        public LevelData Level { get; }
        public LevelState State { get; private set; }
        public bool CanUndo => history.Count > 0;
        public int UndoCount => history.Count;
        public bool IsStuck => !State.Won && !MoveRules.HasLegalMove(State);

        public GameSession(LevelData level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            State = LevelState.CreateInitial(level);
        }

        public MoveResult Move(Direction direction)
        {
            MoveResult result = MoveRules.Move(State, direction);
            if (result.Succeeded)
            {
                // 快照及其内部集合均不可变，因此可以安全保留旧实例，无须共享可写集合或做增量撤销。
                history.Push(State);
                State = result.State;
            }
            return result;
        }

        public bool TryUndo()
        {
            if (!CanUndo) return false;
            State = history.Pop();
            return true;
        }

        public void Reset()
        {
            State = LevelState.CreateInitial(Level);
            history.Clear();
        }
    }
}
