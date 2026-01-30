
namespace RPG.Combat.AI.Modules;

internal class AIModule_Ranger : AIModule
{
    protected override float AdvanceFactor => 0;
    protected override float SnipeFactor => 10f;
    protected override float RegroupFactor => 0.25f;
}
