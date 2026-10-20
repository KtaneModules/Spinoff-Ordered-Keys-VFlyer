using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class XORderedKeysScript : OKeysBaseScript {

	public TextMesh cbLeft, cbRight;
	public KMRuleSeedable rsCore;

    int idxKeySelected = -1, keyCount;
	bool[] keyHL;
	int[] maskKeyIdxes, hiddenKeyIdxes; // Mask is the key that is hovered over.
	static int modIDCnt;
	const int desiredSolveKeyIdx = 7; // 007 for each idx in order, label, label color, key color.
	const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
	List<int[]>[] distinctCombosCurRS = new List<int[]>[3];
	int[][][] refValTables = new int[6][][];
	static List<int[]> permutations;

	void HandleRuleSeed()
    {
		var curRSHandler = rsCore == null ? new MonoRandom(1) : rsCore.GetRNG();
		var comboGenerator = new DistinctComboScript();
		QuickLog("Generating tables with rule seed {0}.", curRSHandler.Seed);
		// Shuffle the table consisting of the distinct values.
        for (var cnt = 4; cnt <= 6; cnt++)
        {
			var newCombo = comboGenerator.GenerateDistinctCombos(cnt).ToArray();
			curRSHandler.ShuffleFisherYates(newCombo); // Reduce bias towards picking in the original order.
			//QuickLogDebug("{0}", newCombo.Length);
			distinctCombosCurRS[cnt - 4] = newCombo.OrderBy(a => curRSHandler.NextDouble()).ToList();
			// Why do you not have a ShuffleArray method in your rule seed script, SpeakingEvil? Why!?			
        }
		// Shuffle the table that is used to determine the values.
		permutations = comboGenerator.GeneratePermutations(6);
        for (var x = 0; x < 6; x++)
        {
			var completedTable = new int[6][];
			// Start with all 720 combinations.
			var remainingPermutations = permutations.ToList();
			curRSHandler.ShuffleFisherYates(remainingPermutations);
			//Debug.Log(remainingPermutations.Count);
			var usedValuesEach = new List<int>[6]; // Keep track of all values that are used here...
            for (var y = 0; y < 6; y++)
            {
				var pickedPermutation = remainingPermutations[curRSHandler.Next(0, remainingPermutations.Count)]; // Pick a random permutation.
				completedTable[y] = pickedPermutation;
				for (var z = 0; z < 6; z++) // For loop for adding each individual values that are used.
				{
					if (usedValuesEach[z] == null)
						usedValuesEach[z] = new List<int>();
					usedValuesEach[z].Add(pickedPermutation[z]);
				}
				remainingPermutations.RemoveAll(a => Enumerable.Range(0, 6).Any(b => usedValuesEach[b].Contains(a[b])));
				//So that it can be filtered out here.
				//Debug.Log(remainingPermutations.Count);
            }
			refValTables[x] = completedTable;
        }


		for (var x = 0; x < distinctCombosCurRS.Length; x++)
			QuickLogDebug("{0} value combinations in reading order: [{1}]", x + 4, distinctCombosCurRS[x].Select(a => a.Select(b => alphabet[b]).Join("")).Join("];["));
		for (var x = 0; x < refValTables.Length; x++)
		{
			QuickLogDebug("Table {0}:", alphabet[x]);
            for (var y = 0; y < refValTables[x].Length; y++)
				QuickLogDebug("{0}", refValTables[x][y].Join(","));
		}

    }

    protected override void Start()
    {
        moduleID = ++modIDCnt;
		HandleRuleSeed();
		keyCount = keySelectables.Length;
		buttonsPressed = new bool[keyCount];
		maskKeyIdxes = new int[keyCount];
		hiddenKeyIdxes = new int[keyCount];
		keyHL = new bool[keyCount];
		for (var x = 0; x < keyCount; x++)
		{
			var y = x;
			keySelectables[x].transform.localPosition = Vector3.back;
			keySelectables[x].OnInteract += delegate {
				if (!buttonsPressed[y] && interactable)
					HandleIdxPress(y);
				return false;
			};
			keySelectables[x].OnHighlight += delegate {
				if (!interactable || buttonsPressed[y]) return;
				keyHL[y] = true;
				var displayedKeyIdx = maskKeyIdxes[y] ^ hiddenKeyIdxes[y];
				if (displayedKeyIdx == desiredSolveKeyIdx) return;
				SetKeyVisuals(y, maskKeyIdxes[y] % 8, maskKeyIdxes[y] / 8 % 8, maskKeyIdxes[y] / 64 % 8);
				if (colorblindDetected)
                {
					cbLeft.text = string.Format("{0}{1}{2}", possibleCBTexts[displayedKeyIdx % 8], possibleDisplayTexts[displayedKeyIdx / 64 % 8], possibleCBTexts[displayedKeyIdx / 8 % 8]);
					cbRight.text = string.Format("M:{0}{1}{2}", possibleCBTexts[maskKeyIdxes[y] % 8], possibleDisplayTexts[maskKeyIdxes[y] / 64 % 8], possibleCBTexts[maskKeyIdxes[y] / 8 % 8]);
                }

			};
			keySelectables[x].OnHighlightEnded += delegate {
				if (!interactable || buttonsPressed[y]) return;
				keyHL[y] = false;
				var displayedKeyIdx = maskKeyIdxes[y] ^ hiddenKeyIdxes[y];
				if (displayedKeyIdx == desiredSolveKeyIdx) return;
				SetKeyVisuals(y, displayedKeyIdx % 8, displayedKeyIdx / 8 % 8, displayedKeyIdx / 64 % 8);
				cbLeft.text = "";
				cbRight.text = "";
			};
		}
		HandleNewStage();
	}

	bool CanTriggerInfraction(int[] maskKeyIdxes, int[] curHiddenKeyIdxes, bool logInfraction = false)
    {
		if (maskKeyIdxes.Length != curHiddenKeyIdxes.Length) return false;
		var maskKeyVals = new List<int>();
		var dispKeyVals = new List<int>();
		for (var x = 0; x < maskKeyIdxes.Length; x++)
        {
			var y = x;
			var displayedKeyIdx = curHiddenKeyIdxes[x] ^ maskKeyIdxes[x];
			var curKeyClrIdx = displayedKeyIdx % 8;
			var curLabClrIdx = displayedKeyIdx / 8 % 8;
			var curLabIdx = displayedKeyIdx / 64 % 8;
			// Desired Key Idx.
			var cntMetDesired = (curKeyClrIdx == 7 ? 1 : 0) + (curLabClrIdx == 0 ? 1 : 0) + (curLabIdx == 0 ? 1 : 0);
			// Disordered Keys Condition
			var cntMetDisord = (curKeyClrIdx == 0 ? 1 : 0) + (curLabClrIdx == 0 ? 1 : 0) + (curLabIdx == 7 ? 1 : 0);
			if (cntMetDesired == 2 ||
				(curKeyClrIdx == 7 && curLabClrIdx != 0 && curLabIdx != 0) || // White keys without the label 0 in black
				(curKeyClrIdx != 7 && curLabIdx == 0) || // Keys with the label 0 that are not white
				curLabClrIdx == 7 || // White colored label
				cntMetDisord > 1 // Basically more than 1 missing property.
				)
			{
				if (logInfraction)
					QuickLog("Infraction detected on key #{0}, the left-most key that is part of a generally invalid state.", x + 1);
				return true;
			}
			if (cntMetDesired == 3) continue; // Skip displayed white keys with a black label 0.
			var maskKeyClrIdx = maskKeyIdxes[x] % 8;
			var maskLabClrIdx = maskKeyIdxes[x] / 8 % 8;
			var maskLabIdx = maskKeyIdxes[x] / 64 % 8;
			maskKeyVals.Add(refValTables[2][refValTables[0][maskKeyClrIdx - 1][y]][refValTables[1][maskLabClrIdx - 1][maskLabIdx - 1]]);
			if (curLabIdx == 7) // Label #
				dispKeyVals.Add(refValTables[5][curKeyClrIdx - 1][curLabClrIdx - 1]);
			else if (curKeyClrIdx == 0) // Black colored key
				dispKeyVals.Add(refValTables[4][refValTables[1][curLabClrIdx - 1][curLabIdx - 1]][x]);
			else if (curLabClrIdx == 0) // Black colored label
				dispKeyVals.Add(refValTables[3][refValTables[1][curKeyClrIdx - 1][y]][curLabIdx - 1]);
			else
				dispKeyVals.Add(refValTables[2][refValTables[0][curKeyClrIdx - 1][y]][refValTables[1][curLabClrIdx - 1][curLabIdx - 1]]);
        }
		//QuickLogDebug("Mv:{0}", maskKeyVals.Join());
		//QuickLogDebug("Dv:{0}", dispKeyVals.Join());
		var distMaskKeyVals = maskKeyVals.Distinct().ToList();
		var maskCombo = maskKeyVals.Select(a => distMaskKeyVals.IndexOf(a));
		//QuickLogDebug("Mc:{0}", maskCombo.Join());
		var distDispKeyVals = dispKeyVals.Distinct().ToList();
		var dispCombo = dispKeyVals.Select(a => distDispKeyVals.IndexOf(a));
		//QuickLogDebug("Dc:{0}", dispCombo.Join());
		return false;
    }

	void HandleNewStage()
    {
		cbLeft.text = "";
		cbRight.text = "";
		var attemptCnt = 0;
	retryGen:
		attemptCnt++;
		var distinctCombos = Enumerable.Range(0, 216).ToArray().Shuffle().Take(keyCount).ToArray();
        for (var x = 0; x < keyCount; x++)
        {
			var newIdxesEach = new int[3];
			var divisor = 1;
			for (var y = 0; y < 3; y++)
			{
				newIdxesEach[y] = (distinctCombos[x] / divisor % 6) + 1;
				divisor *= 6;
			}
			var idxToUse = 0;
			for (var y = 0; y < 3; y++)
				idxToUse = idxToUse * 8 + newIdxesEach[y];
			maskKeyIdxes[x] = idxToUse;
			hiddenKeyIdxes[x] = idxToUse ^ desiredSolveKeyIdx;
        }
		// Gather all permutations that do not break the
		var safePerms = new List<int[]>();
		foreach (var aPerm in permutations)
		{
			if (aPerm.SequenceEqual(aPerm.OrderBy(a => a))) continue;
			
			var hiddenKeyCurPerm = aPerm.Select(a => hiddenKeyIdxes[a]).ToArray();
			if (!CanTriggerInfraction(maskKeyIdxes, hiddenKeyCurPerm))
				safePerms.Add(aPerm);
		}
		//QuickLogDebug("Ps:[{0}]", safePerms.Select(a => a.Join("")).Join("];["));
		var startingPerms = new List<int[]>();
		foreach (var aSafePerm in safePerms)
        {
			var hiddenKeyCurPerm = aSafePerm.Select(a => hiddenKeyIdxes[a]).ToArray();
			var curDispPerm = Enumerable.Range(0, keyCount).Select(a => hiddenKeyCurPerm[a] ^ maskKeyIdxes[a]).ToArray();
			if (curDispPerm.All(a => a != desiredSolveKeyIdx))
				startingPerms.Add(aSafePerm);
		}
		//QuickLogDebug(startingPerms.Count.ToString());
		if (!startingPerms.Any() && attemptCnt < 50) goto retryGen;
		else if (startingPerms.Any())
		{
			var randomPerm = startingPerms.PickRandom();
			hiddenKeyIdxes = randomPerm.Select(a => hiddenKeyIdxes[a]).ToArray();
		}

		QuickLog("The masked keys are {0}", maskKeyIdxes.Select(a => string.Format("{0}{1}{2}", possibleCBTexts[a % 8], possibleDisplayTexts[a / 64 % 8], possibleCBTexts[a / 8 % 8])).Join());
		QuickLog("The hidden keys are {0}", hiddenKeyIdxes.Select(a => string.Format("{0}{1}{2}", possibleCBTexts[a % 8], possibleDisplayTexts[a / 64 % 8], possibleCBTexts[a / 8 % 8])).Join());

		StartCoroutine(HandleResetAnim());
    }

    protected override void HandleIdxPress(int idx)
    {
		if (idxKeySelected == -1)
			idxKeySelected = idx;
		else if (idxKeySelected == idx)
			idxKeySelected = -1;
    }
    protected override IEnumerator HandleResetAnim(float delay = 0.1F, int repeatCount = 5)
    {
		for (var x = 0; x < keyRenderers.Length; x++)
		{
			for (var cnt = 0; cnt < repeatCount; cnt++)
			{
				for (var y = x; y < keyRenderers.Length; y++)
					SetKeyVisuals(y, Random.Range(1, 7), Random.Range(1, 7), Random.Range(1, 7));
				yield return new WaitForSeconds(delay);
			}
			keySelectables[x].transform.localPosition = Vector3.zero;
			mAudio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonRelease, transform);
			//var curKeyVisualsUnHL = false;
			var displayedKeyIdx = maskKeyIdxes[x] ^ hiddenKeyIdxes[x];
			if (displayedKeyIdx != desiredSolveKeyIdx)
				SetKeyVisuals(x, displayedKeyIdx % 8, displayedKeyIdx / 8 % 8, displayedKeyIdx / 64 % 8);
			else
            {
				keyRenderers[x].material.color = Color.white;
				keyTexts[x].text = "0";
				keyTexts[x].color = Color.black;
			}
		}
		interactable = true;
	}

    protected override IEnumerator HandleSolveAnim(float delay = 0.1F, int repeatCount = 5)
    {
		interactable = false;
		moduleSolved = true;
		for (var iter = 0; iter < repeatCount; iter++)
		{
			for (var x = 0; x < keyRenderers.Length; x++)
			{
				keyRenderers[x].material.color = Color.white;
				keyTexts[x].text = "0";
				keyTexts[x].color = Color.black;
				keySelectables[x].transform.localPosition = Vector3.zero;
				mAudio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonRelease, keySelectables[x].transform);
				yield return new WaitForSeconds(delay);
			}
			for (var x = 0; x < keyRenderers.Length; x++)
			{
				keySelectables[x].transform.localPosition = Vector3.back;
				mAudio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, keySelectables[x].transform);
				yield return new WaitForSeconds(delay);
			}
		}
		mAudio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.CorrectChime, transform);
		modSelf.HandlePass();
	}

    protected override void SetKeyVisuals(int keyIdx, int idxMat, int idxTxtClr, int idxTxtDisp)
    {
		if (keyIdx < 0 || keyIdx >= Mathf.Min(keyRenderers.Length, keyTexts.Length)) return;

		var pickedText = possibleDisplayTexts[idxTxtDisp];
		keyRenderers[keyIdx].material.color = possibleMatColors[idxMat];
		keyTexts[keyIdx].color = possibleColorTexts[idxTxtClr];
		keyTexts[keyIdx].text = colorblindDetected ? string.Format("{0}\n{1}\n\n{2}", pickedText, possibleCBTexts[idxTxtClr], possibleCBTexts[idxMat]) : pickedText;
	}

    protected override void RandomizeKeyVisuals(int keyIdx)
    {
		if (keyIdx < 0 || keyIdx >= Mathf.Min(keyRenderers.Length, keyTexts.Length)) return;

		var pickedIDxMat = Random.Range(0, possibleMatKeys.Length);
		var pickedIDxClr = Random.Range(0, possibleColorTexts.Length);
		var pickedText = possibleDisplayTexts.PickRandom();

		keyRenderers[keyIdx].material.color = possibleMatColors[pickedIDxMat];
		keyTexts[keyIdx].color = possibleColorTexts[pickedIDxClr];
		keyTexts[keyIdx].text = colorblindDetected ? string.Format("{0}\n{1}\n\n{2}", pickedText, possibleCBTexts[pickedIDxClr], possibleCBTexts[pickedIDxMat]) : pickedText;
	}

    protected override IEnumerator TwitchHandleForcedSolve()
    {
		yield return HandleSolveAnim(0.1f, 1);
		yield break;
    }
}
