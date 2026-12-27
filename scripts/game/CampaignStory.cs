using System.Collections.Generic;

// Each chapter follows the contract counter, including both sides of engine travel.
internal static class CampaignStory
{
    internal static readonly string[] Opening =
    {
        "My sister Iva taught me to ride the ore rails. Two taps on the steel meant “wait for me.”",
        "The night the Crown took our fleet, I was the courier who delivered its orders. Every captain saw my seal and let the raiders dock.",
        "They stripped my jump drive. Left me a board and a ship too slow to chase them. Then, through the hull, I heard it.",
        "Two taps. A pause. Two more.\nHang on, Iva. I’m coming."
    };

    private static readonly int[] Milestones = { 0, 1, 7, 14, 20, 21 };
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
            "Ren / The raiders sold my jump drive for scrap. The Scrap Keeper runs the yard. I’ll ride in under its scanners.",
            "Ren / Iva’s board clamp was in the haul. Still has the crooked tooth I filed into it so she could grind the old freight lines.",
            "Yard receipt / Sixteen tugs. Forty-three crew. All listed as salvage. I know the clerk’s handwriting. It’s Iva’s.",
            "Ren / Read the weights down the left side and you get a frequency. She used to hide race times in our repair bills.",
            "Iva / Ren, if you hear this, get the flight recorder off the Keeper. Don’t let it melt down the original orders.",
            "Ren / The recorder has my seal stamped on orders sent three days after the raid. Somebody’s still signing my name."
        },
        new[]
        {
            "Ren / The signal’s bouncing off the ice in Glass Reach. Glass Fang is drilling out the echoes, one shaft at a time.",
            "Iva / I’m alive. I stole a minute on the drill radio. You still owe me a rematch on the blue line.",
            "Ren / I answered with the two taps. A dozen miners tapped back. They’ve turned the rails into a switchboard.",
            "Iva / The Crown copied your seal from the courier network. Every ship that trusts it is delivering itself to the yards.",
            "Ren / Glass Fang has the list of ships still listening. I need that list before I can warn them.",
            "Fleet channel / Fourteen captains acknowledged. Two silent. Both tugs went down in Verdant Rift. Iva was aboard the second."
        },
        new[]
        {
            "Ren / Vines have swallowed the freight lines. The Spore Engine keeps pulling wrecks under the canopy.",
            "Tug Nine / We’re breathing through the garden filters. Tell whoever planted mint in the vents we forgive them.",
            "Ren / Found the first crew. They cut a path to the other tug with kitchen knives and a welding torch.",
            "Iva / We can leave when the roots let go. I’ve got a worse problem. The Crown ordered every colony to shut off its shields.",
            "Ren / Both crews are on the tow line. One good hit on the Spore Engine and the winches can pull them free.",
            "Iva / All forty-three accounted for. You came for me. Will you stay for the people who still think those orders came from you?"
        },
        new[]
        {
            "Ren / I gave Iva the captain’s chair. We’re going to the Solar Foundry to find out what’s aimed at those colonies.",
            "Iva / Found a bill for six focusing mirrors, all marked as kitchen supplies. That must be one hell of an oven.",
            "Ren / Sun Eater is charging a beam off the foundry grid. Cutting its power would kill the colony heaters too.",
            "Foundry crew / Bring us the regulator plans. We can turn the mirrors out to space if you keep the patrols busy.",
            "Iva / Mirrors turned. Sun Eater’s holding the last latch shut. Get clear of the lens when it breaks.",
            "Ren / For eleven seconds the night side had a sunrise. Then the heaters came back. The kids on the maintenance channel cheered."
        },
        new[]
        {
            "Ren / The Crown’s relay is somewhere inside this decoy fleet. Every ship out here is broadcasting my apology. I haven’t made it yet.",
            "Iva / Your double gets my name wrong. Let’s see what else it can’t copy.",
            "Ren / The Hollow can fake a voice and a seal. It can’t feel a knock on a rail. We’re sending riders out to every dock.",
            "Dock crews / Two taps to wait. Three to open the line. We’ve got hands on the switches in five sectors.",
            "Iva / The Hollow keeps moving the relay. Follow the one ship that goes quiet when the miners knock.",
            "Ren / The relay’s ours. I told them exactly what I delivered that night. Nobody spoke for a long time. Then a captain asked for my route."
        },
        new[]
        {
            "Ren / Last Orbit. The fleet’s behind us. The Crown of Rust has one order left: bring every tug into the furnace.",
            "Iva / I pulled the receiver out of our ship. Best use I’ve found for a crowbar in years.",
            "Fleet channel / Engines cold. Tugs moored. We’re holding the line by hand until your board reaches the central switch.",
            "Ren / I can take the Crown’s master seal or break it. I know what it costs to trust one courier with everyone’s doors.",
            "Iva / I’ll hold the switch. You break the Crown. And Ren? This time, when I tap twice, please actually wait.",
            "Ren / I waited. Iva climbed onto the back of my board. Together we tapped three times, and every dock in the galaxy opened from the inside."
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
        yield return ("Ren   /   Before the raid",string.Join(" ",Opening));
    }
}
