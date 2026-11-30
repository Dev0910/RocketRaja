namespace RocketRaja.Core
{
    public sealed partial class RedesignEngine
    {
        public const int FinaleDistrictPrestiges = 9;

        public bool GrandFinaleIntroPending => !State.finaleIntroSeen && TutorialActive &&
            State.tutorial.presented == 0 && State.manualTaps.IsZero &&
            State.completedPrestiges.IsZero && State.products[0] == 0;

        public bool GrandFinaleReached => State.completedPrestiges.Value >= FinaleDistrictPrestiges;
        public bool GrandFinaleTargetMet => State.completedPrestiges.Value > FinaleDistrictPrestiges ||
            GrandFinaleReached && State.eligibleEarnings >= State.target;
        public bool CanLightGrandFinale => MutationAllowed() && GrandFinaleTargetMet && !State.grandFinaleLit;

        public bool AcknowledgeGrandFinaleIntro() => GrandFinaleIntroPending &&
            Commit(s => { s.finaleIntroSeen = true; return true; }, structural: false);

        public bool LightGrandFinale() => CanLightGrandFinale &&
            Commit(s => { s.grandFinaleLit = true; return true; });
    }
}
