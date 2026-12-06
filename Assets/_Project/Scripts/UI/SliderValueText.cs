using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows a slider's value as a percent next to it
public class SliderValueText : MonoBehaviour
{
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text label;

    private int shown = -1;

    private void Update()
    {
        // polled because the settings menu sets sliders without firing onValueChanged
        int percent = Mathf.RoundToInt(slider.normalizedValue * 100f);
        if (percent != shown)
        {
            shown = percent;
            label.text = percent + "%";
        }
    }
}
