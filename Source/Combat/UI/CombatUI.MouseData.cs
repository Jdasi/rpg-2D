using Aleya.Math;
using RPG.Combat.Participants;
using RPG.Core;
using RPG.Input.PlayerControl;
using RPG.Skills;
using System.Numerics;

namespace RPG.Combat.UI;

internal partial class CombatUI
{
    private struct MouseData
    {
        [Flags]
        public enum ResetFlags
        {
            CoordChanged = Bits.Bit0,
            AreaChanged = Bits.Bit1,
            ParticipantChanged = Bits.Bit2,
            SkillChanged = Bits.Bit3,
            HoverParticipantChanged = Bits.Bit4,
            CursorEnabled = Bits.Bit5,
        }

        public Vector2i? Coord;
        public Area? Area;
        public CalculateMouseAreaResults LastAreaResult;
        public Vector2? LastMousePos;
        public CombatParticipant? LastHoverParticipant;
        public SkillConfig? ContextualSkill;

        private Bitset _resetFlags;

        public bool IsResetFlagSet(ResetFlags flag)
        {
            return _resetFlags.IsFlagSet((int)flag);
        }

        public void SetResetFlag(ResetFlags flag, bool value)
        {
            _resetFlags.SetFlag((int)flag, value);
        }

        public void ClearResetFlags()
        {
            _resetFlags.Reset();
        }

        public bool HasChangedEnough()
        {
            if (LastMousePos == null)
            {
                return true;
            }

            if (IsResetFlagSet(ResetFlags.CoordChanged
                | ResetFlags.ParticipantChanged
                | ResetFlags.SkillChanged))
            {
                return true;
            }

            return Vector2.DistanceSquared(PlayerControl.LastMousePos, LastMousePos.Value) > 3;
        }
    }
}
