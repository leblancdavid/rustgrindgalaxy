static void Check(bool valid, string rule)
{
    if (!valid) throw new InvalidOperationException(rule);
}

var sequence = new TrickSequence();
sequence.Start(1, "flip");
Check(sequence.Power == 1 && sequence.NextPower == .5f, "Full first start");
sequence.Start(1, "flip");
Check(sequence.Power == .5f && sequence.NextPower == .25f && sequence.RepeatSlot == 2, "Repeated starts");
sequence.Start(2, "flip");
Check(sequence.Power == .25f && sequence.RepeatSlot == 3, "Second binding shares repeat penalty");
sequence.Start(1, "flip");
Check(sequence.Power == .25f, "Original binding keeps repeat penalty");
sequence.Start(1, "other");
Check(sequence.Power == 1, "Separate copy restores power");
sequence.Start(1, "flip");
Check(sequence.Power == 1 && sequence.NextPower == .5f, "Returning after a different trick starts fresh");
sequence.Start(1, "flip");
sequence.Complete("Ollie", 2, false);
Check(sequence.LandingCharge == 0, "Plain jump");
sequence.Complete("Flip", 2, true);
sequence.Complete("Flip", 2, true);
Check(sequence.Summary == "Ollie, Flip x2" && Math.Abs(sequence.LandingCharge - .35f) < .0001f, "Combo");
sequence.Extend(1);
sequence.Extend(1);
Check(!sequence.Expired(4, .5f) && sequence.Expired(1, 0), "Single extension and keeper");
sequence.ClearCombo();
Check(sequence.NextPower == .25f && sequence.AirTricks == 0, "An airborne combo timeout preserves repeats");
sequence.ResetRepeat();
Check(sequence.RepeatSlot == -1 && sequence.Power == 1 && sequence.NextPower == 1, "Touchdown clears repeat preview");
sequence.Start(1, "flip");
Check(sequence.Power == 1, "Same trick after touchdown hits at full power");
for (int i=0;i<20;i++) sequence.Start(1,"flip");
Check(sequence.Power == .25f && sequence.NextPower == .25f, "Sustained repeat floor");
sequence.Start(-1, "grind");
Check(sequence.RepeatSlot == 1 && sequence.Power == 1, "Switch to grind");
sequence.Start(-1, "grind");
Check(sequence.Power == .5f, "Second grind without touching the floor");
sequence.Start(1, "flip");
Check(sequence.Power == 1, "Grind breaks a run of flips");

var timers = new EffectTimers();
timers.Store("boost", 2, 1, false);
timers.Advance(.5f);
timers.Store("boost", 1, 2, true);
timers.Advance(.5f);
Check(timers.Value("boost") == 0, "Weaker repeat cannot extend buff");
timers.Store("shield", 3, float.PositiveInfinity, false);
Check(timers.Consume("shield") == 3 && timers.Consume("shield") == 0, "Consume once");
timers.StartCooldown("hardlight_shield", 4);
timers.StartCooldown("mirror_coil", 4);
timers.Recharge(1, .5f, .5f);
Check(timers.Cooldown("hardlight_shield") == 2 && timers.Cooldown("mirror_coil") == 2.5f, "Recharge bonuses");
timers.Clear();
Check(!timers.Cooldowns.Any() && timers.Clock == 1, "Clear preserves clock");
Console.WriteLine("Rider logic checks passed.");
