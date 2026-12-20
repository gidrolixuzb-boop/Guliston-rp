using UnityEngine;

namespace Guliston.Player
{
    /// <summary>
    /// Player Animator Controller uchun parametr nomlari va tayyor hash qiymatlari.
    /// Animator.SetFloat/SetBool/SetTrigger har kadrda string qidirmasligi uchun hash ishlatiladi.
    ///
    /// Talab qilinadigan parametrlar:
    ///   Speed    (Float)  - gorizontal tezlik, m/s (0 = turibdi, ~3.2 = yurish, ~6 = yugurish)
    ///   Grounded (Bool)   - oyoqlari yerdami?
    ///   Jump     (Trigger)- sakrash boshlandi
    ///   Sprint   (Bool)   - hozir yugurib bormoqdami?
    /// </summary>
    public static class PlayerAnimationParameters
    {
        public const string SpeedName = "Speed";
        public const string GroundedName = "Grounded";
        public const string JumpName = "Jump";
        public const string SprintName = "Sprint";

        public static readonly int Speed = Animator.StringToHash(SpeedName);
        public static readonly int Grounded = Animator.StringToHash(GroundedName);
        public static readonly int Jump = Animator.StringToHash(JumpName);
        public static readonly int Sprint = Animator.StringToHash(SprintName);
    }
}
