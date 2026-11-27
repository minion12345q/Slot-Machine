using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [Header("Economy Settings")]
    public int startingMoney = 1000;
    public int winMultiplier = 5;
    public string moneyFormat = "${0}";

    [Header("UI References")]
    public TMP_Dropdown tmpBetDropdown;
    public TMP_Text tmpMoneyText;

    [SerializeField] private int currentMoney;
    [SerializeField] private int currentBet;
    private int activeBet;

    public int CurrentMoney => currentMoney;
    public int CurrentBet => currentBet > 0 ? currentBet : GetSelectedBetAmount();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"Duplicate EconomyManager component removed from '{gameObject.name}'.", gameObject);
            Destroy(this);
            return;
        }

        Instance = this;
        AutoResolveUIReferences();
        currentMoney = Mathf.Max(0, startingMoney);
    }

    void Start()
    {
        currentBet = GetSelectedBetAmount();
        UpdateMoneyText();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool TryPlaceBet()
    {
        int bet = CurrentBet;
        if (bet <= 0)
        {
            Debug.LogWarning("Invalid bet amount selected.");
            return false;
        }

        if (currentMoney < bet)
        {
            Debug.LogWarning($"Not enough money! Need {bet}, have {currentMoney}.");
            return false;
        }

        currentMoney -= bet;
        activeBet = bet;
        SetDropdownInteractable(false);
        UpdateMoneyText();
        return true;
    }

    public void ResolveSpin(bool won)
    {
        if (won && activeBet > 0)
        {
            int payout = activeBet * Mathf.Max(1, winMultiplier);
            currentMoney += payout;
            UpdateMoneyText();
        }

        activeBet = 0;
        SetDropdownInteractable(true);
    }

    public void AddMoney(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        currentMoney += amount;
        UpdateMoneyText();
    }

    public void ResetMoney()
    {
        currentMoney = Mathf.Max(0, startingMoney);
        activeBet = 0;
        SetDropdownInteractable(true);
        UpdateMoneyText();
    }

    public void OnBetChanged(int selectedIndex)
    {
        currentBet = GetBetAmountAtIndex(selectedIndex);
        ClearUISelection();
        UpdateMoneyText();
    }

    private int GetSelectedBetAmount()
    {
        if (tmpBetDropdown == null || tmpBetDropdown.options.Count == 0)
        {
            return 0;
        }

        return GetBetAmountAtIndex(tmpBetDropdown.value);
    }

    private int GetBetAmountAtIndex(int selectedIndex)
    {
        if (tmpBetDropdown == null || tmpBetDropdown.options.Count == 0)
        {
            return 0;
        }

        int index = Mathf.Clamp(selectedIndex, 0, tmpBetDropdown.options.Count - 1);
        return TryParseBetAmount(tmpBetDropdown.options[index].text, out int parsed) ? parsed : 0;
    }

    private static bool TryParseBetAmount(string text, out int amount)
    {
        amount = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        StringBuilder numberBuilder = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (char.IsDigit(c) || (c == '-' && numberBuilder.Length == 0))
            {
                numberBuilder.Append(c);
            }
        }

        return numberBuilder.Length > 0 && int.TryParse(numberBuilder.ToString(), out amount) && amount > 0;
    }

    private static void ClearUISelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void UpdateMoneyText()
    {
        if (tmpMoneyText == null)
        {
            return;
        }

        string formatted = string.Format(string.IsNullOrEmpty(moneyFormat) ? "{0}" : moneyFormat, currentMoney);
        tmpMoneyText.text = formatted;
    }

    private void SetDropdownInteractable(bool interactable)
    {
        if (!interactable)
        {
            ClearUISelection();
        }

        if (tmpBetDropdown != null)
        {
            tmpBetDropdown.interactable = interactable;
        }
    }

    private void AutoResolveUIReferences()
    {
        if (tmpBetDropdown == null)
        {
            tmpBetDropdown = FindObjectOfType<TMP_Dropdown>();
        }

        if (tmpMoneyText == null)
        {
            tmpMoneyText = FindNonDropdownTMPText();
        }
    }

    private static TMP_Text FindNonDropdownTMPText()
    {
        TMP_Text[] candidates = FindObjectsOfType<TMP_Text>();
        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i].GetComponentInParent<TMP_Dropdown>() == null)
            {
                return candidates[i];
            }
        }

        return null;
    }
}
