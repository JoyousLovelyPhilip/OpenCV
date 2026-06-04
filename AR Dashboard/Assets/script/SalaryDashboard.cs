using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using TMPro;
using Newtonsoft.Json.Linq;
using System.Collections;

public class SalaryDashboard : MonoBehaviour
{
    [Header("Server Settings")]
    [Tooltip("API Base URL (example: http://127.0.0.1:5000 or https://ar-dashboad-2-nm.onrender.com)")]
    public string serverUrl = "http://127.0.0.1:5000";   // 👈 editable in Inspector

    [Header("UI References")]
    public TMP_Dropdown personDropdown;      // Person dropdown
    public TMP_Dropdown monthRangeDropdown;  // Month range dropdown (Jan–Jun / Jul–Dec)
    public TMP_Text personNameText;
    public TMP_Text totalSalaryText;

    [Header("Monthly Sliders (6 slots)")]
    public Slider[] monthSliders;  // 6 sliders assigned in inspector
    public TMP_Text[] monthLabels; // 6 TMP_Text labels assigned in inspector

    private List<string> personList = new List<string>();
    private Dictionary<string, PersonData> allData = new Dictionary<string, PersonData>();

    private int currentPersonIndex = 0;
    private int currentRangeIndex = 0; // 0 = Jan–Jun, 1 = Jul–Dec

    void Start()
    {
        personDropdown.onValueChanged.AddListener(OnPersonChanged);
        monthRangeDropdown.onValueChanged.AddListener(OnRangeChanged);

        // Set up month range dropdown
        monthRangeDropdown.ClearOptions();
        monthRangeDropdown.AddOptions(new List<string> { "Jan - Jun", "Jul - Dec" });

        StartCoroutine(LoadDataFromServer());
    }

    IEnumerator LoadDataFromServer()
    {
        string url = $"{serverUrl}/api/person-data";   // ✅ supports both local + hosted
        Debug.Log($"🌐 Fetching data from: {url}");

        UnityWebRequest req = UnityWebRequest.Get(url);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("❌ Error fetching data: " + req.error);
            yield break;
        }

        string rawJson = req.downloadHandler.text;
        Debug.Log("✅ Raw JSON from API:\n" + rawJson);

        JObject json = JObject.Parse(rawJson);
        foreach (var kv in json)
        {
            string name = kv.Key;
            int total = (int)kv.Value["total_salary"];
            Dictionary<int, int> monthly = new Dictionary<int, int>();

            foreach (var m in kv.Value["monthly"])
            {
                var prop = (JProperty)m;
                int month = int.Parse(prop.Name);
                int salary = (int)prop.Value;
                monthly[month] = salary;

                Debug.Log($"📊 {name} - Month {month}: ₹{salary}");
            }

            allData[name] = new PersonData { totalSalary = total, monthlySalaries = monthly };
            personList.Add(name);
        }

        // Setup dropdown
        personDropdown.ClearOptions();
        personDropdown.AddOptions(personList);

        // Show first person, Jan–Jun by default
        ShowPerson(0, 0);
    }

    void OnPersonChanged(int index)
    {
        Debug.Log($"📂 Person Changed → {personList[index]}");
        currentPersonIndex = index;
        ShowPerson(currentPersonIndex, currentRangeIndex);
    }

    void OnRangeChanged(int index)
    {
        Debug.Log($"📅 Range Changed → {(index == 0 ? "Jan–Jun" : "Jul–Dec")}");
        currentRangeIndex = index;
        ShowPerson(currentPersonIndex, currentRangeIndex);
    }

    void ShowPerson(int personIndex, int rangeIndex)
    {
        if (personIndex < 0 || personIndex >= personList.Count) return;

        string person = personList[personIndex];
        PersonData data = allData[person];

        personNameText.text = $"Total Sales of {person}";
        totalSalaryText.text = $"{data.totalSalary:n0}";

        Debug.Log($"👤 Showing Data for {person} | Total: ₹{data.totalSalary}");

        // Which months to show
        int startMonth = (rangeIndex == 0) ? 1 : 7;
        int endMonth = (rangeIndex == 0) ? 6 : 12;

        // Find max salary for scaling
        int maxSalary = 0;
        foreach (var entry in data.monthlySalaries)
            if (entry.Value > maxSalary) maxSalary = entry.Value;

        // Update 6 sliders
        for (int i = 0; i < 6; i++)
        {
            int month = startMonth + i;
            Slider slider = monthSliders[i];
            TMP_Text label = monthLabels[i];

            int value = data.monthlySalaries.ContainsKey(month) ? data.monthlySalaries[month] : 0;

            // Setup slider
            slider.minValue = 0;
            slider.maxValue = maxSalary;
            slider.value = value;
            slider.interactable = false;

            // Update label
            label.text = $"M{month}\n{value:n0}";

            Debug.Log($"📌 {person} | Month {month} → {value}");
        }
    }

    class PersonData
    {
        public int totalSalary;
        public Dictionary<int, int> monthlySalaries;
    }
}