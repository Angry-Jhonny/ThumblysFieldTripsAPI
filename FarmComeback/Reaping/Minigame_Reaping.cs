using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BunchOfFieldTrips.Reaping
{
    public class Minigame_Reaping : Minigame
    {
        public MinigameHUD minigameHud;

        protected int remaining = 80;

        public override void Initialize(MinigameBase minigameBase, bool scoringMode)
        {
            base.Initialize(minigameBase, scoringMode);

            VirtualReset();
        }

        public override void VirtualStart()
        {
            base.VirtualStart();
            perfect = true;
        }

        public override void VirtualReset()
        {
            if (scoringMode)
                minigameHud.SetScore(score);
            else
                minigameHud.SetRemaining(remaining);
        }

        public override void VirtualUpdate()
        {
            base.VirtualUpdate();
        }
    }
}
