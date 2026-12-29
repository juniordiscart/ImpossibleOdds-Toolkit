namespace ImpossibleOdds.Tests
{
	using System;
	using System.Collections.Generic;
	using System.Linq;
	using NUnit.Framework;

	public class ScriptExecutionOrderResolverTests
	{
		private class A { }
		private class B { }
		private class C { }
		private class D { }
		private class E { }
		private class F { }

		[Test]
		public void Resolve_ChainWithEqualOrders_MovesLaterScriptsUpByOne()
		{
			ScriptExecutionInfo a = Script<A>(0);
			ScriptExecutionInfo b = Script<B>(0);
			ScriptExecutionInfo c = Script<C>(0);
			a.AddExecuteBefore(b);
			b.AddExecuteBefore(c);

			ScriptExecutionOrderResolver.Resolve(new[] { c, b, a });

			Assert.AreEqual(0, a.Order);
			Assert.AreEqual(1, b.Order);
			Assert.AreEqual(2, c.Order);
		}

		[Test]
		public void Resolve_ValidOrders_AreLeftUntouchedWhileAnotherGroupIsResolved()
		{
			ScriptExecutionInfo a = Script<A>(-100);
			ScriptExecutionInfo b = Script<B>(0);
			ScriptExecutionInfo unrelated = Script<C>(42);
			ScriptExecutionInfo d = Script<D>(3);
			ScriptExecutionInfo e = Script<E>(3);
			a.AddExecuteBefore(b);
			d.AddExecuteBefore(e);

			ScriptExecutionOrderResolver.Resolve(new[] { a, b, unrelated, d, e });

			Assert.AreEqual(-100, a.Order);
			Assert.AreEqual(0, b.Order);
			Assert.AreEqual(42, unrelated.Order);
			Assert.AreEqual(3, d.Order);
			Assert.AreEqual(4, e.Order);
		}

		[TestCase(false)]
		[TestCase(true)]
		public void Resolve_TwoFixedScriptsBeforeTheSameScript_SucceedsInAnyInputOrder(bool reversed)
		{
			ScriptExecutionInfo high = Script<A>(100, true);
			ScriptExecutionInfo low = Script<B>(50, true);
			ScriptExecutionInfo c = Script<C>(0);
			if (reversed)
			{
				low.AddExecuteBefore(c);
				high.AddExecuteBefore(c);
			}
			else
			{
				high.AddExecuteBefore(c);
				low.AddExecuteBefore(c);
			}

			ScriptExecutionInfo[] scripts = reversed ? new[] { c, low, high } : new[] { high, low, c };
			ScriptExecutionOrderResolver.Resolve(scripts);

			Assert.AreEqual(101, c.Order);
		}

		[TestCase(0, -10000)] // The example from the documentation.
		[TestCase(-10000, -10000)]
		[TestCase(-20000, -20000)]
		public void Resolve_ScriptBeforeFixedScript_MovesBelowItOnlyWhenNeeded(int currentOrder, int expectedOrder)
		{
			ScriptExecutionInfo a = Script<A>(currentOrder);
			ScriptExecutionInfo fixedScript = Script<B>(-9999, true);
			a.AddExecuteBefore(fixedScript);

			ScriptExecutionOrderResolver.Resolve(new[] { a, fixedScript });

			Assert.AreEqual(expectedOrder, a.Order);
			Assert.AreEqual(-9999, fixedScript.Order);
		}

		[Test]
		public void Resolve_RequiredOrderOutOfRange_ThrowsAndChangesNothing()
		{
			ScriptExecutionInfo a = Script<A>(0);
			ScriptExecutionInfo fixedScript = Script<B>(int.MinValue, true);
			a.AddExecuteBefore(fixedScript);

			Assert.Throws<ImpossibleOddsException>(() => ScriptExecutionOrderResolver.Resolve(new[] { a, fixedScript }));

			Assert.AreEqual(0, a.Order);
		}

		[Test]
		public void Resolve_ScriptBetweenFixedScriptsWithRoom_FitsInBetween()
		{
			ScriptExecutionInfo first = Script<A>(10, true);
			ScriptExecutionInfo middle = Script<B>(0);
			ScriptExecutionInfo last = Script<C>(12, true);
			first.AddExecuteBefore(middle);
			middle.AddExecuteBefore(last);

			ScriptExecutionOrderResolver.Resolve(new[] { first, middle, last });

			Assert.AreEqual(11, middle.Order);
		}

		[Test]
		public void Resolve_Diamond_SatisfiesAllRules()
		{
			ScriptExecutionInfo a = Script<A>(0);
			ScriptExecutionInfo b = Script<B>(0);
			ScriptExecutionInfo c = Script<C>(0);
			ScriptExecutionInfo d = Script<D>(0);
			a.AddExecuteBefore(b);
			a.AddExecuteBefore(c);
			b.AddExecuteBefore(d);
			c.AddExecuteBefore(d);

			ScriptExecutionOrderResolver.Resolve(new[] { d, c, b, a });

			Assert.AreEqual(0, a.Order);
			Assert.AreEqual(1, b.Order);
			Assert.AreEqual(1, c.Order);
			Assert.AreEqual(2, d.Order);
		}

		[Test]
		public void Resolve_FixedScriptsInWrongOrder_ThrowsWithBothNamesAndValues()
		{
			ScriptExecutionInfo a = Script<A>(10, true);
			ScriptExecutionInfo b = Script<B>(5, true);
			a.AddExecuteBefore(b);

			ImpossibleOddsException e = Assert.Throws<ImpossibleOddsException>(() => ScriptExecutionOrderResolver.Resolve(new[] { a, b }));

			StringAssert.Contains($"{nameof(A)} has a fixed execution order of 10", e.Message);
			StringAssert.Contains($"{nameof(B)}, which has a fixed execution order of 5", e.Message);
		}

		[Test]
		public void Resolve_NoRoomBetweenFixedScripts_ThrowsNamingTheScriptsInBetween()
		{
			ScriptExecutionInfo first = Script<A>(10, true);
			ScriptExecutionInfo middle = Script<B>(0);
			ScriptExecutionInfo last = Script<C>(11, true);
			first.AddExecuteBefore(middle);
			middle.AddExecuteBefore(last);

			ImpossibleOddsException e = Assert.Throws<ImpossibleOddsException>(() => ScriptExecutionOrderResolver.Resolve(new[] { first, middle, last }));

			StringAssert.Contains($"{nameof(A)} -> {nameof(B)} -> {nameof(C)}", e.Message);
		}

		[Test]
		public void Resolve_FailedResolve_ChangesNothing()
		{
			ScriptExecutionInfo a = Script<A>(0);
			ScriptExecutionInfo b = Script<B>(0);
			ScriptExecutionInfo fixedHigh = Script<C>(10, true);
			ScriptExecutionInfo fixedLow = Script<D>(5, true);
			a.AddExecuteBefore(b);
			fixedHigh.AddExecuteBefore(fixedLow);

			Assert.Throws<ImpossibleOddsException>(() => ScriptExecutionOrderResolver.Resolve(new[] { a, b, fixedHigh, fixedLow }));

			Assert.AreEqual(0, a.Order);
			Assert.AreEqual(0, b.Order);
		}

		[Test]
		public void Resolve_Cycle_ThrowsWithTheCycle()
		{
			ScriptExecutionInfo a = Script<A>(0);
			ScriptExecutionInfo b = Script<B>(0);
			ScriptExecutionInfo c = Script<C>(0);
			a.AddExecuteBefore(b);
			b.AddExecuteBefore(c);
			c.AddExecuteBefore(a);

			ImpossibleOddsException e = Assert.Throws<ImpossibleOddsException>(() => ScriptExecutionOrderResolver.Resolve(new[] { a, b, c }));

			string[] rotations = { "A -> B -> C -> A", "B -> C -> A -> B", "C -> A -> B -> C" };
			Assert.IsTrue(rotations.Any(e.Message.Contains), e.Message);
		}

		[Test]
		public void Resolve_CycleWithScriptsLeadingIntoIt_ThrowsWithOnlyTheCycle()
		{
			// E and D lead into the B <-> C cycle, F hangs off it; none of them are part of it.
			ScriptExecutionInfo b = Script<B>(0);
			ScriptExecutionInfo c = Script<C>(0);
			ScriptExecutionInfo d = Script<D>(0);
			ScriptExecutionInfo e = Script<E>(0);
			ScriptExecutionInfo f = Script<F>(0);
			e.AddExecuteBefore(d);
			d.AddExecuteBefore(b);
			b.AddExecuteBefore(c);
			c.AddExecuteBefore(b);
			c.AddExecuteBefore(f);

			foreach (ScriptExecutionInfo[] input in new[] { new[] { f, e, d, c, b }, new[] { b, c, d, e, f } })
			{
				ImpossibleOddsException exception = Assert.Throws<ImpossibleOddsException>(() => ScriptExecutionOrderResolver.Resolve(input));

				Assert.IsTrue(exception.Message.Contains("B -> C -> B") || exception.Message.Contains("C -> B -> C"), exception.Message);
				StringAssert.DoesNotContain(nameof(D), exception.Message);
				StringAssert.DoesNotContain(nameof(F), exception.Message);
			}
		}

		[Test]
		public void Resolve_LargeRandomGraphs_SatisfyAllRules()
		{
			System.Random random = new System.Random(1234);
			Type[] types = typeof(int).Assembly.GetExportedTypes().Take(40).ToArray();

			for (int iteration = 0; iteration < 50; ++iteration)
			{
				List<ScriptExecutionInfo> scripts = types.Select(t => new ScriptExecutionInfo(null, t, random.Next(-5, 5))).ToList();

				// Only add rules from lower to higher index, so there are no cycles.
				for (int i = 0; i < scripts.Count; ++i)
				{
					for (int j = i + 1; j < scripts.Count; ++j)
					{
						if (random.NextDouble() < 0.05)
						{
							scripts[i].AddExecuteBefore(scripts[j]);
						}
					}
				}

				Dictionary<ScriptExecutionInfo, int> original = scripts.ToDictionary(s => s, s => s.Order);
				bool wasValid = scripts.All(s => s.ExecuteBefore.All(after => s.Order < after.Order));

				ScriptExecutionOrderResolver.Resolve(scripts.OrderBy(_ => random.Next()).ToList());

				foreach (ScriptExecutionInfo script in scripts)
				{
					foreach (ScriptExecutionInfo after in script.ExecuteBefore)
					{
						Assert.Less(script.Order, after.Order, $"Iteration {iteration}: {script.Type.Name} before {after.Type.Name}");
					}

					if (!script.HasDependencies || wasValid)
					{
						Assert.AreEqual(original[script], script.Order, $"Iteration {iteration}: {script.Type.Name} should not have moved.");
					}
				}
			}
		}

		private static ScriptExecutionInfo Script<T>(int order, bool isFixed = false)
		{
			return new ScriptExecutionInfo(null, typeof(T), order, isFixed);
		}
	}
}
