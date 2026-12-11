using System.Collections.Generic;
using System.Text;
using NUnit.Framework;

namespace RpgInventory.Tests
{
    public sealed class ItemGeneratorTests
    {
        #region Fixture

        private TestWorld world;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            world.Dispose();
        }

        private string Fingerprint(int seed, int count)
        {
            ItemGenerator generator = world.Generator(seed);
            StringBuilder builder = new StringBuilder();

            for (int i = 0; i < count; i++)
            {
                ItemInstance item = generator.Create(world.Sword, 12, 0.5f);
                builder.Append(item.DisplayName).Append('|').Append(item.Rarity.Id);

                for (int a = 0; a < item.Affixes.Count; a++)
                {
                    builder.Append('|').Append(item.Affixes[a].AffixId).Append('=').Append(item.Affixes[a].Value);
                }

                builder.Append('\n');
            }

            return builder.ToString();
        }

        #endregion

        #region Determinism

        [Test]
        public void SameSeed_ProducesIdenticalItems()
        {
            Assert.AreEqual(Fingerprint(1234, 50), Fingerprint(1234, 50));
        }

        [Test]
        public void DifferentSeeds_ProduceDifferentItems()
        {
            Assert.AreNotEqual(Fingerprint(1, 50), Fingerprint(2, 50));
        }

        #endregion

        #region Affix Rules

        [Test]
        public void AffixCount_StaysInsideTheRarityRange()
        {
            ItemGenerator generator = world.Generator(7);

            for (int i = 0; i < 300; i++)
            {
                ItemInstance item = generator.Create(world.Sword, 5);
                Assert.GreaterOrEqual(item.Affixes.Count, 0);
                Assert.LessOrEqual(item.Affixes.Count, item.Rarity.MaxAffixes);

                if (item.Rarity == world.Magic)
                {
                    Assert.GreaterOrEqual(item.Affixes.Count, 1);
                }
            }
        }

        [Test]
        public void Affixes_RespectAllowedCategories()
        {
            ItemGenerator generator = world.Generator(11);

            for (int i = 0; i < 200; i++)
            {
                ItemInstance helm = generator.Create(world.Helm, 5, 0f, world.Rare);

                for (int a = 0; a < helm.Affixes.Count; a++)
                {
                    Assert.IsTrue(helm.Affixes[a].Definition.Allows(ItemCategory.Helmet));
                    Assert.AreNotSame(world.Sharp, helm.Affixes[a].Definition);
                    Assert.AreNotSame(world.OfTheWolf, helm.Affixes[a].Definition);
                }
            }
        }

        [Test]
        public void Affixes_NeverRepeatOnOneItem()
        {
            ItemGenerator generator = world.Generator(3);
            HashSet<string> seen = new HashSet<string>();

            for (int i = 0; i < 200; i++)
            {
                ItemInstance sword = generator.Create(world.Sword, 5, 0f, world.Rare);
                seen.Clear();

                for (int a = 0; a < sword.Affixes.Count; a++)
                {
                    Assert.IsTrue(seen.Add(sword.Affixes[a].AffixId));
                }
            }
        }

        [Test]
        public void Affixes_StopWhenThePoolRunsOut()
        {
            ItemGenerator generator = world.Generator(5);
            ItemInstance helm = generator.Create(world.Helm, 5, 0f, world.Rare);

            Assert.AreEqual(2, helm.Affixes.Count);
        }

        [Test]
        public void AffixValues_UseTheTierForTheItemLevel()
        {
            ItemGenerator generator = world.Generator(21);

            for (int i = 0; i < 200; i++)
            {
                AssertSharpRange(generator.Create(world.Sword, 5, 0f, world.Rare), 1f, 3f);
                AssertSharpRange(generator.Create(world.Sword, 15, 0f, world.Rare), 5f, 8f);
            }
        }

        [Test]
        public void TryGetTier_PicksTheHighestUnlockedTier()
        {
            Assert.IsTrue(world.Sharp.TryGetTier(10, out AffixTier tier));
            Assert.AreEqual(10, tier.minItemLevel);
            Assert.IsTrue(world.Sharp.TryGetTier(9, out tier));
            Assert.AreEqual(1, tier.minItemLevel);
            Assert.IsFalse(world.Sharp.TryGetTier(0, out _));
        }

        private void AssertSharpRange(ItemInstance item, float min, float max)
        {
            for (int a = 0; a < item.Affixes.Count; a++)
            {
                if (item.Affixes[a].Definition == world.Sharp)
                {
                    Assert.GreaterOrEqual(item.Affixes[a].Value, min);
                    Assert.LessOrEqual(item.Affixes[a].Value, max);
                }
            }
        }

        #endregion

        #region Rarity And Names

        [Test]
        public void NonEquippableItems_AreAlwaysPlainCommon()
        {
            ItemGenerator generator = world.Generator(9);

            for (int i = 0; i < 50; i++)
            {
                ItemInstance ore = generator.Create(world.Ore, 20, 5f);
                Assert.AreSame(world.Common, ore.Rarity);
                Assert.AreEqual(0, ore.Affixes.Count);
            }
        }

        [Test]
        public void MinimumRarity_IsNeverUndercut()
        {
            ItemGenerator generator = world.Generator(13);

            for (int i = 0; i < 200; i++)
            {
                Assert.GreaterOrEqual(generator.Create(world.Sword, 5, 0f, null, world.Magic).Rarity.Tier, 1);
            }
        }

        [Test]
        public void DisplayName_CombinesPrefixBaseAndSuffix()
        {
            ItemInstance sword = world.Item(world.Sword, world.Rare);
            Assert.AreEqual("Longsword", sword.DisplayName);

            sword.AddAffix(new RolledAffix(world.OfTheBear, 7f));
            Assert.AreEqual("Longsword of the Bear", sword.DisplayName);

            sword.AddAffix(new RolledAffix(world.Sharp, 2f));
            sword.AddAffix(new RolledAffix(world.OfTheWolf, 1f));
            Assert.AreEqual("Sharp Longsword of the Bear", sword.DisplayName);
        }

        [Test]
        public void Value_ScalesWithRarityAndAffixes()
        {
            ItemInstance common = world.Item(world.Sword);
            ItemInstance rare = world.Item(world.Sword, world.Rare);
            rare.AddAffix(new RolledAffix(world.Sharp, 2f));

            Assert.AreEqual(20, common.UnitValue);
            Assert.AreEqual(96, rare.UnitValue);
            Assert.AreEqual(12, world.Stack(world.Ore, 6).TotalValue);
        }

        [Test]
        public void CanStackWith_RequiresSameDefinitionAndNoAffixes()
        {
            Assert.IsTrue(world.Stack(world.Ore, 1).CanStackWith(world.Stack(world.Ore, 3)));
            Assert.IsFalse(world.Stack(world.Ore, 1).CanStackWith(world.Stack(world.Ingot, 3)));
            Assert.IsFalse(world.Item(world.Sword).CanStackWith(world.Item(world.Sword)));
        }

        #endregion
    }
}
