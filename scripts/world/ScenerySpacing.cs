using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    // Horizontal extents from the foot, including projecting roofs, the full
    // rotor disc and the hoist at both limits of its swing. Natural clusters
    // may interleave their crowns; keep a wider berth around built structures.
    private static (float Left,float Right,bool Wild) Footprint(Form form) => form switch
    {
        Form.Derrick => (34,75,false), Form.Windmill => (39,39,false), Form.Dock => (38,38,false),
        Form.Arch => (23,103,false), Form.Pillar => (24,38,false), Form.Obelisk => (23,23,false),
        Form.Hotel => (32,32,false), Form.Tower => (28,28,false), Form.Billboard => (41,41,false),
        Form.Tank => (42,42,false), Form.Stack => (18,18,false), Form.Vent => (76,76,false),
        Form.Antenna => (29,29,false), Form.Dish => (39,39,false), Form.Stanchion => (20,20,false),
        Form.Scrap => (74,64,false), Form.Pipes => (51,51,false), Form.Drum => (34,34,false),
        Form.Kiln or Form.TeslaCoil or Form.CoolantPump or Form.SunShrine or Form.Radome => (39,39,false),
        Form.Collector or Form.Loader or Form.Windsock or Form.Marquee or Form.CoreDrill or Form.Magazine => (56,56,false),
        Form.Heliconia or Form.Sunflower or Form.Yucca or Form.SeaFan or Form.ShelfFungus or Form.BasaltColumns
            or Form.Fumarole or Form.SunAloe or Form.LanternCaps or Form.Serac or Form.Pitcher => (68,68,true),
        // Include the longest side shoots, root lean and growth in the
        // clearance against structures. Wild neighbors only test the roots.
        Form.Fern => (155,155,true),
        Form.Grass or Form.Shards or Form.Geode => (144,144,true),
        Form.Snowbank or Form.Broadleaf or Form.Palm => (132,132,true),
        Form.Coral or Form.Tubes or Form.Kelp => (119,119,true),
        Form.Fir or Form.Pine or Form.Rubble => (99,99,true),
        _ => (90,90,true)
    };

    private sealed class SceneryRow
    {
        private readonly List<(float X,float Left,float Right,bool Wild)> _sites = new();

        public bool Fits(float x,float left,float right,bool wild)
        {
            foreach (var other in _sites)
            {
                if (wild && other.Wild)
                {
                    if (Mathf.Abs(other.X-x)<10) return false;
                }
                else if (other.Right+6 > x-left && other.Left-6 < x+right) return false;
            }
            return true;
        }

        public bool Reserve(float x,float left,float right,bool wild=false)
        {
            if (!Fits(x,left,right,wild)) return false;
            _sites.Add((x,x-left,x+right,wild));
            return true;
        }

        public bool Place(Form form,float x,float scale,float slope=0)
        {
            var (left,right,wild) = Footprint(form);
            // Deck scatter can lean by 45 degrees. Include the overhang
            // of the top of the prop on the downhill side.
            float tilt = (wild ? 156 : 110)*Mathf.Sin(slope);
            left += Mathf.Max(0,tilt);
            right += Mathf.Max(0,-tilt);
            return Reserve(x,left*scale,right*scale,wild);
        }

        // Rows are filled one stretch at a time. Keep the end of the previous
        // stretch so that a wide canopy or boom still occupies the next one.
        public void Advance(float x) => _sites.RemoveAll(site => site.Right < x-360);
    }

    private readonly SceneryRow _backdrop = new(), _deckProps = new(), _frontLip = new(), _pylons = new();

    // Called before dressing the route. Tall trees can reach into the beam,
    // sign and moving hoist. Shorter deck props need only clear the two feet.
    internal void ReserveGantry(float center,float width,float postOffset)
    {
        _backdrop.Reserve(center,width/2,width/2);
        _deckProps.Reserve(center-postOffset,16,16);
        _deckProps.Reserve(center+postOffset,16,16);
    }

    internal void ReserveSignal(float x,float radius)
    {
        _deckProps.Reserve(x,radius,radius);
        _frontLip.Reserve(x,radius,radius);
    }
}
