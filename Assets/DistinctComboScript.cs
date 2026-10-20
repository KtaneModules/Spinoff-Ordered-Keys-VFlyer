using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class DistinctComboScript {

	static Dictionary<int, List<int[]>> distinctCombos = new Dictionary<int, List<int[]>>
		{
			{ 0, new List<int[]> { new int[0] } }
		},
		permutations = new Dictionary<int, List<int[]>>();

	public List<int[]> GenerateDistinctCombos(int itemCount = 6)
	{
		// Find if the combo has already been created for that many items.
		var iterStart = itemCount;
		List<List<int>> combos;
		if (distinctCombos.ContainsKey(iterStart))
		{
			//Debug.LogFormat("Found {0}", iterStart);
			return distinctCombos[iterStart].Select(a => a.ToArray()).ToList();
		}
		else if (itemCount < 0) // Failsafe.
			return null;
		else
		{ // If there are no valid ones, start on the last iteration.
			iterStart = distinctCombos.Keys.Max();
			//Debug.LogFormat("Last iteration: {0}", iterStart);
			combos = distinctCombos[iterStart].Select(a => a.ToList()).ToList();
		}
		// Do the distinct combo generation here.
		for (var x = iterStart; x < itemCount; x++)
        {
			var y = x + 1;
			var nextCombo = new List<List<int>>();
			foreach (var aCombo in combos)
            {
				// Check for any possible items that can be used in that combo.
				var allowedItems = aCombo.Distinct().ToList();
				if (!allowedItems.Any())
					allowedItems.Add(0);
				else
					allowedItems.Add(allowedItems.Max() + 1);
				// Add each possible scenario in that combo.
				foreach (var anItem in allowedItems)
					nextCombo.Add(aCombo.Concat(new[] { anItem }).ToList());
            }
			if (!distinctCombos.ContainsKey(y))
				distinctCombos.Add(y, nextCombo.Select(b => b.ToArray()).ToList());
			//Debug.LogFormat("[{0}]", nextCombo.Select(a => a.Select(b => alphabet[b]).Join("")).Join("];["));
			combos = nextCombo;
        }
		return combos.Select(a => a.ToArray()).ToList();
	}

	public List<int[]> GeneratePermutations(int itemCount = 6)
	{
		// Find if the combo has already been created for that many items.
		List<List<int>> combos;
		if (permutations.ContainsKey(itemCount))
			return permutations[itemCount].Select(a => a.ToArray()).ToList();
		else if (itemCount < 0) // Failsafe.
			return null;
		else
			combos = new List<List<int>> { new List<int>() };
		for (var x = 0; x < itemCount; x++)
        {
			var y = x + 1;
			var nextCombo = new List<List<int>>();
			foreach (var aCombo in combos)
            {
				var remainingOptionsCurCombo = Enumerable.Range(0, itemCount).Where(a => !aCombo.Contains(a)).ToArray();
				foreach (var option in remainingOptionsCurCombo)
					nextCombo.Add(aCombo.Concat(new[] { option }).ToList());
            }
			combos = nextCombo;
		}
		if (!permutations.ContainsKey(itemCount))
			permutations.Add(itemCount, combos.Select(b => b.ToArray()).ToList());
		return combos.Select(a => a.ToArray()).ToList();
	}
}
