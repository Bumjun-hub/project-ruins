using System;
using System.Collections.Generic;
using NUnit.Framework;
using ProjectRuins.Simulation;

namespace ProjectRuins.Tests
{
    public sealed class DecayTests
    {
        private static DecayModel Car(int seed = 1707, string id = "E-inner-car") =>
            new DecayModel(seed, id, DecayMaterial.PaintedSteel);

        [Test]
        public void VersionOneMatchesReferenceCar()
        {
            var state = Car().Evaluate(10);
            Assert.That(state.Wear, Is.EqualTo(.1108707175187903).Within(1e-12));
            Assert.That(state.Corrosion, Is.EqualTo(.14580198052535764).Within(1e-12));
        }

        [Test]
        public void ClockRestoresEveryNonLivingSiteInReverseOrder()
        {
            var clock = new SimulationClock();
            var sites = IntersectionPlan.Generate(1707);
            var snapshot = new Dictionary<string, DecayState>();
            int visits = 0;
            clock.TimeChanged += year =>
            {
                foreach (var site in sites)
                {
                    var material = DecayModel.PrimaryMaterial(site.Kind);
                    if (!material.HasValue)
                    {
                        Assert.That(site.Kind, Is.EqualTo(SiteKind.Tree));
                        continue;
                    }
                    var state = new DecayModel(1707, site.Id, material.Value).Evaluate(year);
                    if (visits == 0) snapshot.Add(site.Id, state);
                    else if (year == 10) Assert.That(state, Is.EqualTo(snapshot[site.Id]), site.Id);
                    else Assert.That(state.Wear, Is.GreaterThan(snapshot[site.Id].Wear));
                }
                visits++;
            };
            clock.Seek(10);
            sites.Reverse();
            clock.Seek(1000);
            clock.Seek(10);
            Assert.That(visits, Is.EqualTo(3));
            Assert.That(snapshot.Count, Is.EqualTo(57));
        }

        [Test]
        public void InitialDamageSurvivesSeeksAndClamping()
        {
            var initial = new DecayState(.2, .3);
            var model = new DecayModel(int.MinValue, "panel", DecayMaterial.Steel, initial);
            var early = model.Evaluate(.25);
            Assert.That(early.Wear, Is.GreaterThan(initial.Wear));
            Assert.That(early.Corrosion, Is.GreaterThan(initial.Corrosion));
            Assert.That(model.Evaluate(double.MaxValue), Is.EqualTo(model.Evaluate(1000)));
            Assert.That(model.Evaluate(.25), Is.EqualTo(early));
            Assert.That(model.Evaluate(0), Is.EqualTo(initial));
            Assert.That(model.Evaluate(-1), Is.EqualTo(initial));
            var full = new DecayState(1, 1);
            Assert.That(new DecayModel(0, "full", DecayMaterial.Steel, full).Evaluate(500), Is.EqualTo(full));
        }

        [Test]
        public void AllMaterialsStayBoundedAndMonotonic()
        {
            foreach (DecayMaterial material in Enum.GetValues(typeof(DecayMaterial)))
            {
                var model = new DecayModel(int.MaxValue, "surface", material);
                var previous = model.Initial;
                for (int i = 0; i <= 1000; i++)
                {
                    var state = model.Evaluate(i);
                    Assert.That(state.Wear, Is.InRange(previous.Wear, 1d));
                    Assert.That(state.Corrosion, Is.InRange(previous.Corrosion, 1d));
                    previous = state;
                }
                if (material != DecayMaterial.Steel && material != DecayMaterial.PaintedSteel)
                    Assert.That(previous.Corrosion, Is.Zero);
            }
        }

        [Test]
        public void SeedAndIdIndependentlyVaryBothChannels()
        {
            var reference = Car().Evaluate(25);
            foreach (var other in new[] { Car(471), Car(id: "E-outer-car") })
            {
                var state = other.Evaluate(25);
                Assert.That(state.Wear, Is.Not.EqualTo(reference.Wear));
                Assert.That(state.Corrosion, Is.Not.EqualTo(reference.Corrosion));
            }
            Assert.That(Car().Evaluate(25), Is.EqualTo(reference));
        }

        [Test]
        public void MaterialChangesDurabilityAndRustProtection()
        {
            DecayState Sample(DecayMaterial material) => new DecayModel(0, "same", material).Evaluate(30);
            Assert.That(Sample(DecayMaterial.Wood).Wear, Is.GreaterThan(Sample(DecayMaterial.Concrete).Wear));
            Assert.That(Sample(DecayMaterial.Steel).Corrosion,
                Is.GreaterThan(Sample(DecayMaterial.PaintedSteel).Corrosion));
        }

        [Test]
        public void EnvironmentChangesAreReversible()
        {
            var car = Car();
            var baseline = car.Evaluate(50);
            var dry = car.Evaluate(50, new DecayEnvironment(1, 0, 0, 1));
            Assert.That(dry.Corrosion, Is.Zero);
            Assert.That(dry.Wear, Is.Positive);
            var wet = car.Evaluate(50, new DecayEnvironment(1, 1, 1, 1));
            Assert.That(wet.Corrosion, Is.GreaterThan(baseline.Corrosion));
            Assert.That(wet.Wear, Is.GreaterThan(baseline.Wear));
            Assert.That(car.Evaluate(50, DecayEnvironment.Baseline), Is.EqualTo(baseline));
        }

        [Test]
        public void BadInputsFailBeforeUse()
        {
            Assert.Throws<ArgumentException>(() => Car(id: " "));
            Assert.Throws<ArgumentException>(() => Car(id: null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DecayModel(0, "x", (DecayMaterial)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DecayModel(0, "x", DecayMaterial.Wood, rulesVersion: 2));
            Assert.Throws<ArgumentException>(() => new DecayModel(0, "x", DecayMaterial.Wood, new DecayState(0, .1)));
            foreach (double value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -.01, 1.01 })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => new DecayState(value, 0));
                Assert.Throws<ArgumentOutOfRangeException>(() => new DecayState(0, value));
                Assert.Throws<ArgumentOutOfRangeException>(() => new DecayEnvironment(.5, value, .5, .5));
                if (double.IsNaN(value) || double.IsInfinity(value))
                    Assert.Throws<ArgumentOutOfRangeException>(() => Car().Evaluate(value));
            }
        }
    }
}
