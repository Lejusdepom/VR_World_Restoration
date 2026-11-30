using UnityEngine;

public class SkyDropdownController : MonoBehaviour
{
    public CloudController cloudController;

    public void OnSkyChanged(int option)
    {
        switch (option)
        {
            case 0:
                cloudController.SetCloudySky();
                break;
            case 1:
                cloudController.SetPartlyCloudySky();
                break;
            case 2:
                cloudController.SetClearSky();
                break;
            default:
                Debug.LogWarning($"Opção de céu desconhecida: {option}", this);
                break;
        }
    }
}
