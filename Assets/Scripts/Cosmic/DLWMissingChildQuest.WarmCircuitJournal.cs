namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private static string WarmCircuitFlightSkill => DLWWarmCircuitMentorService.Stage("electronics") is >=1 and <=3 ? "electronics" :
            DLWWarmCircuitMentorService.Stage("diagnostics") is >=1 and <=3 ? "diagnostics" :
            DLWWarmCircuitMentorService.Stage("materials") is >=1 and <=3 ? "materials" : null;

        internal bool NavigateToWarmCircuitMentor()
        {
            if(!slums||WarmCircuitFlightSkill==null||capsule==null||!capsule.isActiveAndEnabled||
                capsule.IsMovementLocked||DLWOnlineWorldRuntime.IsObservingContract)return false;
            var target=FindStoryTarget("SpyGuildStation");
            var navigation=ui.GetComponent<DLWObjectNavigationRuntime>();
            return target!=null&&navigation!=null&&navigation.NavigateToSectorQuest(target);
        }
    }
}
