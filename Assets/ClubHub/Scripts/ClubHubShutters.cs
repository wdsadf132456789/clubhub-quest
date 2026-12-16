using System.Collections;
using UnityEngine;

namespace ClubHub
{
    public sealed class ClubHubShutters : MonoBehaviour
    {
        public Transform left, right;
        bool moving;

        public void Enter(ClubHubPlayer player,string destination)
        {
            if(moving) return;
            if(!left || !right) { player.Travel(destination); return; }
            StartCoroutine(Open(player,destination));
        }

        IEnumerator Open(ClubHubPlayer player,string destination)
        {
            moving=true;
            Vector3 a=left.position, b=right.position;
            Vector3 scale=left.localScale;
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.38f)
            {
                float f=Mathf.SmoothStep(0,.99f,t);
                left.position=Vector3.Lerp(a,a+(a-b)*.5f,f);
                right.position=Vector3.Lerp(b,b+(b-a)*.5f,f);
                left.localScale=right.localScale=new Vector3(scale.x*(1-f),scale.y,scale.z);
                yield return null;
            }
            player.Travel(destination);
            // Restore the panels if a network room prevents travel.
            yield return null;
            left.position=a;
            right.position=b;
            left.localScale=right.localScale=scale;
            moving=false;
        }
    }
}
