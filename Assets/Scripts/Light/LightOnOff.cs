using UnityEngine;

public class LightOnOff : MonoBehaviour
{
    float lightTime = 0f;

    Light myLight;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        myLight = GetComponent<Light>();
        myLight.enabled = true;    
    }   

    // Update is called once per frame
    void Update()
    {
        
        
            lightTime += Time.deltaTime;
            if (lightTime >= 2f)
            {
               myLight.enabled = !myLight.enabled;
            
                lightTime -= 2f;
        }
       
        

    }
}
