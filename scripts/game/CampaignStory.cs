using System.Collections.Generic;

// Each chapter follows the contract counter, including both sides of engine travel.
internal static class CampaignStory
{
    internal static readonly string[] Opening =
    {
        "Iva? Ma? Pa? Can anybody hear me?\nMy optics come back on. I’m under the ore lift. Both my legs are crushed.",
        "I was drilling the last hole of my shift when the Iron Vow shot out the lift cables. Why raid Rill? We’re a handful of mining bots on a backwater planet.",
        "Both leg coils still work. I bolt them under my old skateboard and wire them to my hip sockets. Easy now… I’m hovering.",
        "Two taps. A pause. Two more. My sister Iva’s signal for “wait for me.”\nIt’s coming through the pipes from the loading yard."
    };

    // One short caption per stretch. The pipe has no voice, just the knocks.
    internal static readonly string[] MineRadio =
    [
        "Ren / Iva? I’m following the pipe to the yard.",
        "Ren / A Vow sentry. Its guns are wrecked.",
        "Pipe / Tap tap … tap tap.",
        "Ren / All three charging bays are cold.",
        "Ren / Iva? I’m in the yard. Where are you?",
        "Ren / Someone wired a recorder to the pipe. It’s looping.",
        "Ren / Three sets of tracks. They stop at Berth Six.",
        "Ren / Our tug’s still in orbit. I can beam up from here."
    ];

    private static readonly int[] Milestones = { 0, 1, 7, 14, 20, 21 };
    internal static readonly string[] Signals = ["Yard switch","Ice echoes","Tug rescue","Mirror array","False signal","Fleet channel"];
    // Short messages for the ride into a guardian arena. The log and the
    // ending remain tied to successful extraction.
    internal static readonly string[] Approach =
    {
        "Iva / The Keeper’s press hits the deck. Jump on the last tick.",
        "Ren / Hear that whistle? Glass Fang’s cutting the air above the line.",
        "Tug Nine / The roots close in pairs. Leave your board between them.",
        "Iva / Get clear of that column, Ren. The mirrors go all the way up.",
        "Dock crew / The Hollow can light two lanes. Take the dark one.",
        "Iva / I’ve got the switch. Watch for the patterns it stole from the others."
    };

    private static readonly string[][] Chapters =
    {
        new[]
        {
            "Ren / The ship left a hot trail across the Rust Belt. If I can get a probe out ahead of it, I might find my family.",
            "Ren / I know that survey spike. Iva scratched our names into it the day we struck water under Nine. There’s a yard number on it now.",
            "Yard receipt / Iron Vow transport 6. Forty-three miners taken from Rill. Three from Shaft Nine: surveyor, welder, lift mechanic.",
            "Ren / Iva, Pa, Ma. All three on the same ship. Someone punched a radio frequency into the margin with a survey spike.",
            "Iva / Ren? I left the knocks on repeat in case you woke up. The Scrap Keeper has our flight recorder. Get it before the press does.",
            "Ren / I saw them on the recorder. The Vow marched my family into a freight hold and welded the doors shut. Next stop: Glass Reach."
        },
        new[]
        {
            "Ren / The ice carries sound for miles. I’m picking up the shift whistle from home. Somebody brought the whole rig here.",
            "Iva / I’m alive. Stole a minute on the drill radio. The Vow locks us in the pits until we cut our quota. They even meter our charge.",
            "Ren / I tapped twice on a drill pipe. A dozen miners answered in turn, all the way down to the bottom of the ice.",
            "Iva / They need crews who can work hot seams. They’ve split us up. Pa went to a foundry. They put Ma on a lift as big as a town.",
            "Ren / Glass Fang stamps every work order with the next crew transfer. I can catch Iva’s tug if I get that stamp.",
            "Fleet channel / Two prison tugs down in Verdant Rift. Survey crew aboard the second. Iron Vow salvage teams inbound."
        },
        new[]
        {
            "Ren / The Spore Engine’s pulling the wrecks under the canopy. I can still see a survey light blinking between the roots.",
            "Tug Nine / We’ve got the doors off. Your sister’s outside with a saw. She says to tell you she’s winning.",
            "Ren / Found the first crew. They’ve been feeding power down the tow cable to keep the other tug’s batteries alive.",
            "Iva / I marked a line through the roots. When you see my light, duck. I remember how tall you are.",
            "Ren / We’ve got both crews on the winch. The Spore Engine’s wound itself around the cable. One good hit should do it.",
            "Iva / You got us out. Look at you, little brother. Is that the board I gave you? Scoot over. I know where they sent Pa."
        },
        new[]
        {
            "Ren / Iva’s at the helm. We’re following a shipment of heat shields to the Solar Foundry. Every weld ends in a little hook. Pa’s work.",
            "Iva / Pa billed the Vow for six focusing mirrors under kitchen supplies. That must be one hell of an oven.",
            "Ren / The mirrors feed Sun Eater. The welders work inside the furnace, and the guards keep the cooling suits on the other side of the door.",
            "Foundry crew / Your pa rigged the mirrors to swing out into space. Get us the regulator plans and we can cool the whole floor.",
            "Iva / Mirrors turned. Sun Eater’s holding the last latch shut. Get clear of the lens when it breaks.",
            "Ren / Pa came out last, carrying two welders on his back. He checked my wiring, tightened one bolt and held on to me all the way to orbit."
        },
        new[]
        {
            "Ren / Ma’s on the radio. She says she’s safe and I should go home. Six ships are sending the same message, down to the little cough.",
            "Iva / The Hollow copied her voice off a shift report. Listen. That cough is Pa dropping a wrench.",
            "Ren / Ma built every lift on Rill. Three taps on the cage meant “open up.” The Hollow can fake her voice. Let’s try steel.",
            "Dock crews / We passed your knocks along the mooring lines. One ship answered. Its lift crew just cut the guards’ power.",
            "Iva / The Hollow keeps moving the relay. Follow the one ship that goes quiet when the miners knock.",
            "Ren / We have the relay. Pa found Ma’s plans. The Vow took our crews to rebuild the Crown of Rust. Her lift feeds every load of ore into its heart."
        },
        new[]
        {
            "Ren / Last Orbit. The Crown controls the locks on every pit in the Vow’s fleet. Ma’s been building a second switch underneath the lift.",
            "Iva / Pa just got a real voice through. Ma wants to know if you put a fuse on that board. Please tell me you put a fuse on it.",
            "Fleet channel / Welders on the doors. Survey crews on the rails. Every miner from Rill is listening for the all clear.",
            "Ren / There’s Ma, down on the last cage. Two taps, a pause, two more. She’s going back for the night shift. I’ll wait.",
            "Iva / I’ve got the switch. Break the Crown, Ren. Then wait for Ma to knock.",
            "Ren / I waited. Three taps. Every cage opened. Ma rode up with the night shift. Back on Rill, we plugged in around our kitchen table. All four of us."
        }
    };

    internal static string At(int sector, int cleared)
    {
        int index = System.Array.IndexOf(Milestones,cleared);
        return index < 0 ? "" : Chapters[sector][index];
    }

    internal static IEnumerable<(string Title,string Text)> Archive(GameData data)
    {
        for (int sector = data.Sector; sector >= 0; sector--)
            for (int i = Milestones.Length-1; i >= 0; i--)
                if (sector < data.Sector || Milestones[i] <= data.Objective)
                    yield return ($"{Campaign.Sectors[sector]}   /   {(i == 0 ? "Arrival" : $"Clear {Milestones[i]}")}", Chapters[sector][i]);
        yield return ("Ren   /   Rill, Shaft Nine",string.Join("\n",Opening) +
            "\nThe knocks led me to a recorder wired to a pipe. Three sets of tracks ended at an empty berth. I beamed up to our tug to follow the trail.");
    }
}
