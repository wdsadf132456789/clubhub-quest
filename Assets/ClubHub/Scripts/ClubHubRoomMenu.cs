#if UNITY_ANDROID || UNITY_EDITOR
using UnityEngine;

namespace ClubHub
{
    // A controller-only input surface. No OS keyboard or gaze focus is required.
    public sealed class ClubHubRoomMenu : MonoBehaviour
    {
        static readonly string[] Keys = { "1","2","3","4","5","6","7","8","9","DEL","0","JOIN" };
        static readonly string[] Maps = { "DormRoom", "ClubCenter", "LoftDorm", "LoungeRoom", "PracticeRoom", "NeonLanes", "CoralCove", "ShootingRange" };
        static readonly string[] MapNames = { "Dorm", "Club Center", "Skyline Loft", "Lounge", "Practice", "Neon Lanes", "Coral Cove", "Shooting Range" };
        static readonly Color Mint = new(.46f,1,.87f), Sky = new(.6f,.87f,1f), Muted = new(.72f,.81f,.94f);

        readonly TextMesh[] digits = new TextMesh[12], rows = new TextMesh[4];
        TextMesh title, info, help;
        GameObject pad;
        ClubHubGameHub hub;
        ClubHubPlayer player;
        int choice, revision, rowCount, destination;
        bool latched, backHeld, keypad;
        string input;
        bool Rejoin => !hub.Online && ClubHubGameHub.IsCode(hub.Code);

        public void Open(ClubHubGameHub connection, ClubHubPlayer owner)
        {
            if (!title) Build();
            hub = connection;
            player = owner;
            latched = backHeld = true;
            Home();
        }

        void Build()
        {
            title = ClubHubWorldUI.Caption(transform,"Heading",.298f,.013f,Sky);
            title.fontStyle = FontStyle.Bold;
            info = ClubHubWorldUI.Caption(transform,"Room details",.19f,.01f,Color.white);
            help = ClubHubWorldUI.Caption(transform,"Controls",-.304f,.009f,Muted);
            for (int i = 0; i < rows.Length; i++)
                rows[i] = ClubHubWorldUI.Caption(transform,"Room option",.075f-.09f*i,.012f,Color.white);

            pad = new GameObject("Room keypad");
            pad.transform.SetParent(transform,false);
            for (int i = 0; i < Keys.Length; ++i)
            {
                float x = (i%3 - 1)*.243f, y = .09f - i/3*.094f;
                ClubHubWorldUI.AddPanel(pad.transform,new Vector3(x,y,.012f),.21f,.087f);
                digits[i] = ClubHubWorldUI.Caption(pad.transform,Keys[i],y,.011f,Color.white);
                digits[i].transform.localPosition = new Vector3(x,y,0);
            }
        }

        void Home()
        {
            choice = 0;
            keypad = false;
            input = "";
            Draw();
        }

        public bool Navigate(Vector2 stick, bool triggerPressed, bool back)
        {
            bool close = back && !backHeld;
            backHeld = back;
            if (close)
            {
                if (hub.Connecting) hub.Leave();
                else if (!keypad) return false;
                Home();
                return true;
            }
            if (revision != hub.Revision)
            {
                // A new connection or a guest changing maps can replace the selected action.
                // Do not execute a different action under a pending trigger press.
                Home();
                return true;
            }

            if (stick.sqrMagnitude < .1f) latched = false;
            if (!latched && Mathf.Max(Mathf.Abs(stick.x),Mathf.Abs(stick.y)) > .65f)
            {
                latched = true;
                if (keypad && Mathf.Abs(stick.x) > Mathf.Abs(stick.y))
                    choice = choice / 3 * 3 + (choice % 3 + (stick.x > 0 ? 1 : 2)) % 3;
                else if (Mathf.Abs(stick.y) > .65f)
                {
                    int count = keypad ? 12 : rowCount;
                    choice = (choice + (stick.y < 0 ? 1 : -1)*(keypad ? 3 : 1) + count) % count;
                }
                Draw();
            }

            if (!triggerPressed) return true;
            if (keypad) EnterKey();
            else if (hub.Connecting) { hub.Leave(); Home(); }
            else if (hub.Online)
            {
                if (choice == 0) return false;
                if (choice == rowCount - 1) { hub.Leave(); Home(); }
                else if (destination >= 0 && player)
                {
                    player.Travel(Maps[destination]);
                    return false;
                }
            }
            else if (choice == 0) { hub.Create(); Home(); }
            else if (choice == 1) { keypad = true; choice = 0; input = ""; Draw(); }
            else if (choice == 2 && Rejoin) { hub.Join(hub.Code); Home(); }
            else return false;
            return true;
        }

        void EnterKey()
        {
            if (choice == 11)
            {
                if (input.Length != 4) return;
                hub.Join(input);
                Home();
                return;
            }
            if (choice == 9)
            {
                if (input.Length > 0) input = input.Substring(0,input.Length-1);
            }
            else if (input.Length < 4)
            {
                input += Keys[choice];
                if (input.Length == 4) choice = 11;
            }
            Draw();
        }

        void Row(string caption)
        {
            bool active = rowCount == choice;
            var text = rows[rowCount++];
            text.gameObject.SetActive(true);
            text.color = active ? Mint : Color.white;
            ClubHubSign.SetFittedText(text,active ? ">   " + caption + "   <" : caption,.012f,.86f,.072f);
        }

        void Draw()
        {
            revision = hub.Revision;
            rowCount = 0;
            pad.SetActive(keypad);
            string heading = "MULTIPLAYER", detail = hub.Status;
            string hint = "Stick  Select     Trigger  Choose     B  Back";
            if (keypad)
            {
                heading = "JOIN ROOM";
                detail = string.Join("   ",input.PadRight(4,'_').ToCharArray());
                for (int i = 0; i < digits.Length; ++i)
                {
                    var label = digits[i];
                    label.color = i == choice ? Mint : i == 11 && input.Length < 4 ? Muted : Color.white;
                    ClubHubSign.SetFittedText(label,choice == i ? "[ " + Keys[i] + " ]" : Keys[i],.01f,.16f,.059f);
                }
            }
            else if (hub.Connecting) Row("Cancel");
            else if (hub.Online)
            {
                heading = "ROOM   " + hub.Code;
                int nearby = hub.InMap(hub.Scene);
                detail = hub.Count + " / 8 online     •     " + (nearby + 1) + " on this map";
                Row("Back to settings");
                destination = -1;
                int most = 0;
                for (int i = 0; i < Maps.Length; i++)
                {
                    int n = hub.InMap(Maps[i]);
                    if (Maps[i] != hub.Scene && n > most) { most = n; destination = i; }
                }
                if (destination >= 0) Row("Meet in " + MapNames[destination] + " (" + most + ")");
                Row("Leave room");
                hint = "Share the four digits with friends on Quest or Web";
            }
            else
            {
                Row("Create room");
                Row("Join with code");
                if (Rejoin) Row("Rejoin " + hub.Code);
                Row("Back");
            }

            for (int i = rowCount; i < rows.Length; i++) rows[i].gameObject.SetActive(false);
            ClubHubSign.SetFittedText(title,heading,.013f,.88f,.074f);
            ClubHubSign.SetFittedText(info,detail,keypad ? .015f : .0095f,.91f,.079f);
            ClubHubSign.SetFittedText(help,hint,.0087f,.87f,.051f);
        }
    }
}
#endif
