using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SpinControl : MonoBehaviour
{
    private const int FrameCount = 4;
    private const int MaxReferenceDepth = 16;
    private const float ColumnTolerance = 0.05f;
    private const string LeverPullParameter = "HasPulledLever";

    private static int lastInputHandledFrame = -1;

    private Animator animator;
    private Image symbolImage;
    private SpriteRenderer symbolSpriteRenderer;
    private bool isPaused = false;
    private Coroutine spinCoroutine;

    public float randomNumber;
    public GameObject referenceSymbol;
    public float animationOffset;
    public float minSpinDuration = 1.5f;
    public float maxSpinDuration = 3f;
    public float minSlotStopDelay = 0.5f;
    public float maxSlotStopDelay = 1.5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        lastInputHandledFrame = -1;
    }

    void Awake()
    {
        animator = GetComponent<Animator>();
        symbolImage = GetComponent<Image>();
        symbolSpriteRenderer = GetComponent<SpriteRenderer>();

        // Pick one of the 4 discrete frame normalized times (0, 0.25, 0.5, 0.75) so followers align to valid frames.
        if (referenceSymbol == null)
        {
            randomNumber = Random.Range(0, FrameCount) / (float)FrameCount;
        }
    }

    void Start()
    {
        float startOffset = GetFrameIndex() / (float)FrameCount;
        randomNumber = startOffset;

        animator.Play("spinning", 0, startOffset);
        SetPaused(true);
    }

    public void StartSpin()
    {
        StartSpin(GetSpinDuration());
    }

    public void StartSpin(float duration)
    {
        if (spinCoroutine != null)
        {
            StopCoroutine(spinCoroutine);
        }

        SetPaused(false);
        spinCoroutine = StartCoroutine(StopAfterSpinCoroutine(Mathf.Max(0f, duration)));
    }

    private IEnumerator StopAfterSpinCoroutine(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (!isPaused)
            {
                elapsed += Time.deltaTime;
            }

            yield return null;
        }

        SetPaused(true);
        spinCoroutine = null;
        Debug.Log("Spin Stopped Automatically");

        if (!AnySpinRunning(FindObjectsOfType<SpinControl>()))
        {
            CheckSpinResult();
        }
    }

    private void SetPaused(bool paused)
    {
        isPaused = paused;
        animator.speed = isPaused ? 0f : 1f;
        if (isPaused)
        {
            animator.Update(0f);
        }
    }

    private float GetSpinDuration()
    {
        SpinControl root = GetRootControl();
        float duration = GetRandomInRange(root.minSpinDuration, root.maxSpinDuration);
        int slotIndex = GetSlotIndex();
        for (int i = 0; i < slotIndex; i++)
        {
            duration += GetRandomInRange(root.minSlotStopDelay, root.maxSlotStopDelay);
        }

        return duration;
    }

    private SpinControl GetRootControl(int depth = 0)
    {
        if (TryGetReferenceSpinControl(depth, out SpinControl spinControl))
        {
            return spinControl.GetRootControl(depth + 1);
        }

        return this;
    }

    private static float GetRandomInRange(float minValue, float maxValue)
    {
        float clampedMin = Mathf.Max(0f, Mathf.Min(minValue, maxValue));
        float clampedMax = Mathf.Max(0f, Mathf.Max(minValue, maxValue));
        return Random.Range(clampedMin, clampedMax);
    }

    private int GetSlotIndex()
    {
        List<List<SpinControl>> columns = GetColumnsSortedLeftToRight();
        for (int i = 0; i < columns.Count; i++)
        {
            if (columns[i].Contains(this))
            {
                return i;
            }
        }

        return 0;
    }

    private static List<List<SpinControl>> GetColumnsSortedLeftToRight()
    {
        SpinControl[] allControls = FindObjectsOfType<SpinControl>();
        List<float> columnXPositions = new List<float>();
        List<List<SpinControl>> columns = new List<List<SpinControl>>();

        for (int i = 0; i < allControls.Length; i++)
        {
            float x = allControls[i].transform.position.x;
            if (!TryFindColumnIndex(columnXPositions, x, out int columnIndex))
            {
                columnXPositions.Add(x);
                columns.Add(new List<SpinControl>());
                columnIndex = columns.Count - 1;
            }

            columns[columnIndex].Add(allControls[i]);
        }

        List<int> order = new List<int>(columns.Count);
        for (int i = 0; i < columns.Count; i++)
        {
            order.Add(i);
        }

        order.Sort((a, b) => columnXPositions[a].CompareTo(columnXPositions[b]));

        List<List<SpinControl>> sortedColumns = new List<List<SpinControl>>(columns.Count);
        for (int i = 0; i < order.Count; i++)
        {
            List<SpinControl> column = columns[order[i]];
            column.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));
            sortedColumns.Add(column);
        }

        return sortedColumns;
    }

    private Sprite GetCurrentSprite()
    {
        if (symbolImage != null)
        {
            return symbolImage.sprite;
        }

        return symbolSpriteRenderer != null ? symbolSpriteRenderer.sprite : null;
    }

    private static void CheckSpinResult()
    {
        List<List<SpinControl>> columns = GetColumnsSortedLeftToRight();
        if (columns.Count < 3)
        {
            return;
        }

        Sprite firstSprite = columns[0][columns[0].Count / 2].GetCurrentSprite();
        bool allSame = firstSprite != null;
        for (int i = 1; i < columns.Count && allSame; i++)
        {
            Sprite columnSprite = columns[i][columns[i].Count / 2].GetCurrentSprite();
            if (columnSprite != firstSprite)
            {
                allSame = false;
            }
        }

        Debug.Log(allSame ? "you won" : "you lost");

        EconomyManager economy = GetEconomyManager();
        if (economy != null)
        {
            economy.ResolveSpin(allSame);
        }
    }

    private static EconomyManager GetEconomyManager()
    {
        return EconomyManager.Instance != null ? EconomyManager.Instance : FindObjectOfType<EconomyManager>();
    }

    private static bool AnySpinRunning(SpinControl[] allControls)
    {
        for (int i = 0; i < allControls.Length; i++)
        {
            if (allControls[i].spinCoroutine != null)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryFindColumnIndex(List<float> columnXPositions, float x, out int index)
    {
        for (int i = 0; i < columnXPositions.Count; i++)
        {
            if (Mathf.Abs(columnXPositions[i] - x) < ColumnTolerance)
            {
                index = i;
                return true;
            }
        }

        index = -1;
        return false;
    }

    private int GetFrameIndex(int depth = 0)
    {
        if (TryGetReferenceSpinControl(depth, out SpinControl spinControl))
        {
            int baseFrame = spinControl.GetFrameIndex(depth + 1);
            int offsetFrames = Mathf.RoundToInt(animationOffset);
            return ((baseFrame + offsetFrames) % FrameCount + FrameCount) % FrameCount;
        }

        return NormalizedToFrameIndex(randomNumber);
    }

    private bool TryGetReferenceSpinControl(int depth, out SpinControl spinControl)
    {
        if (referenceSymbol != null && depth < MaxReferenceDepth && referenceSymbol.TryGetComponent<SpinControl>(out spinControl))
        {
            return true;
        }

        spinControl = null;
        return false;
    }

    private static int NormalizedToFrameIndex(float normalizedTime)
    {
        int frame = Mathf.RoundToInt(Mathf.Repeat(normalizedTime, 1f) * FrameCount);
        return ((frame % FrameCount) + FrameCount) % FrameCount;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            HandleSpinInput();
        }
    }

    /// <summary>
    /// Handles a UI spin button click using the same spin/pause toggle flow as Spacebar.
    /// </summary>
    public void OnSpinButtonClicked()
    {
        HandleSpinInput();
    }

    /// <summary>
    /// Static entry point for controllers or UI buttons to trigger spin or pause/resume once per frame.
    /// </summary>
    public static void TriggerSpin()
    {
        HandleSpinInput();
    }

    private static void HandleSpinInput()
    {
        if (lastInputHandledFrame == Time.frameCount)
        {
            return;
        }

        lastInputHandledFrame = Time.frameCount;
        ClearUISelection();

        SpinControl[] allControls = FindObjectsOfType<SpinControl>();
        if (!AnySpinRunning(allControls))
        {
            EconomyManager economy = GetEconomyManager();
            if (economy != null && !economy.TryPlaceBet())
            {
                return;
            }

            TriggerLeverPull();

            List<List<SpinControl>> columns = GetColumnsSortedLeftToRight();
            if (columns.Count > 0)
            {
                SpinControl firstRoot = columns[0][0].GetRootControl();
                float stopTime = GetRandomInRange(firstRoot.minSpinDuration, firstRoot.maxSpinDuration);

                for (int col = 0; col < columns.Count; col++)
                {
                    if (col > 0)
                    {
                        SpinControl columnRoot = columns[col][0].GetRootControl();
                        stopTime += GetRandomInRange(columnRoot.minSlotStopDelay, columnRoot.maxSlotStopDelay);
                    }

                    for (int row = 0; row < columns[col].Count; row++)
                    {
                        columns[col][row].StartSpin(stopTime);
                    }
                }
            }

            Debug.Log("Animation Started");
            return;
        }

        bool targetPaused = false;
        for (int i = 0; i < allControls.Length; i++)
        {
            if (allControls[i].spinCoroutine != null && !allControls[i].isPaused)
            {
                targetPaused = true;
                break;
            }
        }

        for (int i = 0; i < allControls.Length; i++)
        {
            if (allControls[i].spinCoroutine != null)
            {
                allControls[i].SetPaused(targetPaused);
            }
        }

        Debug.Log(targetPaused ? "Animation Paused" : "Animation Resumed");
    }

    private static void TriggerLeverPull()
    {
        Animator leverAnimator = FindLeverAnimator();
        if (leverAnimator != null)
        {
            leverAnimator.SetTrigger(LeverPullParameter);
        }
    }

    private static Animator FindLeverAnimator()
    {
        Animator[] animators = FindObjectsOfType<Animator>();
        for (int i = 0; i < animators.Length; i++)
        {
            for (int j = 0; j < animators[i].parameters.Length; j++)
            {
                if (animators[i].parameters[j].name == LeverPullParameter)
                {
                    return animators[i];
                }
            }
        }

        GameObject leverObject = GameObject.Find("Lever");
        return leverObject != null ? leverObject.GetComponent<Animator>() : null;
    }

    private static void ClearUISelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
