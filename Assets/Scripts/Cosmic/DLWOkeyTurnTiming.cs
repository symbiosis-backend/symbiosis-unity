namespace MahjongGame.Cosmic
{
    internal sealed class DLWOkeyTurnTiming
    {
        private object round;
        private int seat;
        private bool drawing,finished,initialized;
        private float due;

        // Presentation-only renders must not restart the opponent's action clock.
        internal bool Observe(object round,int seat,bool drawing,bool finished,float now,out float dueAt)
        {
            bool changed=!initialized || !object.ReferenceEquals(this.round,round) ||
                this.seat!=seat || this.drawing!=drawing || this.finished!=finished;
            if(changed)
            {
                this.round=round;this.seat=seat;this.drawing=drawing;this.finished=finished;
                due=now+.85f;initialized=true;
            }
            dueAt=due;return changed;
        }
    }
}
