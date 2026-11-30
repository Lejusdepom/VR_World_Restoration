using UnityEngine;

public class SkyDropdownController : MonoBehaviour
{
    public CloudController cloudController;
    public RainController rainController;

    void Start()
    {
        OnSkyChanged(0);
    }

    public void OnSkyChanged(int option)
    {
        if (cloudController == null || rainController == null)
        {
            Debug.LogWarning("Assign both the cloud and rain controllers to the sky dropdown.", this);
            return;
        }

        switch (option)
        {
            case 0:
                cloudController.SetClearSky();
                break;
            case 1:
                cloudController.SetPartlyCloudySky();
                break;
            case 2:
                cloudController.SetCloudySky();
                break;
            case 3:
                cloudController.SetRainySky();
                break;
            default:
                Debug.LogWarning($"Opção de céu desconhecida: {option}", this);
                return;
        }

        rainController.SetRaining(option == 3);
    }
}
