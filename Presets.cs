using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;

namespace BloodHD
{
    internal static class Presets
    {
        const string Defaults=@"version=14
sound=1
music=1
sound_volume=50
music_volume=35
sensitivity=150
invert_y=0
detail=2
pixel_lighting=1
renderer=1
quality=1
normal_maps=1
vr_turn=45
vr_laser=1
vr_crosshair=1
vr_move_hand=0
cheats=0
god_mode=0
antialiasing=3
bloom=1
tonemap=1
ambient_occlusion=2
reflections=2
fullscreen=1
fullscreen_mode=0
resolution_width=0
resolution_height=0
vsync=0
fps_limit=60
vr_refresh_rate=0
vr_render_scale=100
run_lock=0
mouse_look=1
crosshair=1
crosshair_number=1
field_of_view=90
language=en
subtitles=1";
        // Optional preset. Replacing the complete map avoids duplicate keys.
        // Old files, including customized controller bindings, are backed up.
        const string Modern=@"version=2
bind=move_forward key 26
bind=move_forward axis- 1
bind=move_backward key 22
bind=move_backward axis+ 1
bind=strafe_left key 4
bind=strafe_left axis- 0
bind=strafe_right key 7
bind=strafe_right axis+ 0
bind=run key 225
bind=run key 229
bind=run_latch button 7
bind=jump key 224
bind=jump key 44
bind=jump key 228
bind=jump button 3
bind=crouch key 6
bind=crouch button 8
bind=turn_left key 80
bind=turn_right key 79
bind=look_up key 82
bind=look_down key 81
bind=fire_primary mouse 1
bind=fire_primary axis+ 5
bind=fire_alternate mouse 3
bind=fire_alternate axis+ 4
bind=use key 8
bind=use button 0
bind=grab key 10
bind=next_weapon wheel 0
bind=next_weapon button 10
bind=prev_weapon wheel 1
bind=prev_weapon button 9
bind=prev_item key 20
bind=next_item key 27
bind=next_item button 4
bind=use_item key 9
bind=use_item button 2
bind=drop_weapon key 76
bind=third_person key 25
bind=flashlight key 15
bind=medkit key 11
bind=binoculars key 28
bind=night_goggles key 17
bind=the_eye key 12
bind=proximity_bomb key 19
bind=remote_bomb key 21
bind=time_bomb key 23
bind=detonate key 5
bind=detonate button 11
bind=crosshair key 14
bind=strafe key 226
bind=taunt key 29
bind=message key 16
bind=weapon_slot_1 key 30
bind=weapon_slot_1 key 89
bind=weapon_slot_2 key 31
bind=weapon_slot_2 key 90
bind=weapon_slot_3 key 32
bind=weapon_slot_3 key 91
bind=weapon_slot_4 key 33
bind=weapon_slot_4 key 92
bind=weapon_slot_5 key 34
bind=weapon_slot_5 key 93
bind=weapon_slot_6 key 35
bind=weapon_slot_6 key 94
bind=weapon_slot_7 key 36
bind=weapon_slot_7 key 95
bind=weapon_slot_8 key 37
bind=weapon_slot_8 key 96
bind=weapon_slot_9 key 38
bind=weapon_slot_9 key 97
bind=weapon_slot_10 key 39
bind=weapon_slot_10 key 98";
        public static string Patch(string original,int preset,bool controls,bool invert,int limit)
        {
            Util.Check(preset>=0 && preset<=3 && (limit==0 || (limit>=30 && limit<=1000)),"Preset");
            var edits=new Dictionary<string,string>();
            if(preset!=0)
            {
                bool light=preset==1,high=preset==3;
                edits["renderer"]="1";
                edits["quality"]=light?"0":"1";
                edits["pixel_lighting"]="1";
                edits["normal_maps"]=light?"0":"1";
                edits["antialiasing"]=preset.ToString(Util.Inv);
                edits["ambient_occlusion"]=(preset-1).ToString(Util.Inv);
                edits["reflections"]=(preset-1).ToString(Util.Inv);
                edits["bloom"]=light?"0":"1";
                edits["tonemap"]="1";
                edits["detail"]=high?"2":"1";
                edits["fps_limit"]=limit.ToString(Util.Inv);
            }
            if(controls)
            {
                edits["invert_y"]=invert?"1":"0";
                edits["mouse_look"]="1";edits["run_lock"]="0";
            }
            bool fresh=original==null;
            string[] lines=(original??Defaults).Replace("\r","").TrimEnd('\n').Split('\n');
            if(fresh && Util.German)edits["language"]="de";
            string[] keys=Defaults.Replace("\r","").Split('\n').Select(l=>l.Split('=')[0]).ToArray();
            string reason=Util.T("Unbekanntes Profilformat. Mit OpenBlood2 0.7.0 einmal speichern.",
                "Unknown profile format. Save settings once with OpenBlood2 0.7.0.");
            Util.Check(lines.Length==keys.Length && lines[0]=="version=14",reason);
            for(int i=0;i<lines.Length;i++)
            {
                string key=keys[i];
                Util.Check(lines[i].StartsWith(key+"=",StringComparison.Ordinal),reason);
                if(edits.ContainsKey(key))lines[i]=key+"="+edits[key];
            }
            return String.Join("\n",lines)+"\n";
        }
        static string ReadExisting(string f)
        {
            if(!File.Exists(f))return null;
            Util.Check((File.GetAttributes(f)&FileAttributes.ReparsePoint)==0 && new FileInfo(f).Length<131072,"Unexpected settings file");
            return File.ReadAllText(f,new UTF8Encoding(false,true));
        }
        internal static string Reference(string original,int width,int height,bool german)
        {
            Util.Check(width>=640 && height>=480 && width<=16384 && height<=16384,"Screen size");
            string basis=Patch(original,3,true,true,120);
            var fixedValues=new Dictionary<string,string>{
                {"sound","1"},{"music","1"},{"sound_volume","50"},{"music_volume","35"},
                {"sensitivity","150"},{"fullscreen","1"},{"fullscreen_mode","0"},{"vsync","0"},
                {"resolution_width",width.ToString(Util.Inv)},{"resolution_height",height.ToString(Util.Inv)},
                {"crosshair","1"},{"crosshair_number","1"},{"field_of_view","90"},
                {"language",german?"de":"en"},{"subtitles","1"}
            };
            var lines=basis.TrimEnd('\n').Split('\n');
            for(int i=0;i<lines.Length;i++)
            {
                string key=lines[i].Split('=')[0],value;
                if(fixedValues.TryGetValue(key,out value))lines[i]=key+"="+value;
            }
            return String.Join("\n",lines)+"\n";
        }
        internal static string PortDir(Settings s,bool stock)
        {
            Util.Check(Discovery.Port(s.Port) && Util.HashFile(Path.Combine(s.Port,"blood2.exe"))==Launch.PortSha,
                Util.T("Geprüftes OpenBlood2 0.7.0 auswählen.","Select the verified OpenBlood2 0.7.0 folder."));
            if(!stock){Launch.ValidateProfile(s);return Util.Full(s.Profile);}
            string parent=Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            Util.Check(Discovery.Local(parent),"APPDATA");
            string dir=Path.Combine(parent,"OpenBlood2","Blood2");
            Util.SafeFolder(dir);return dir;
        }
        internal static string CheckReference(string dir,bool german,int width,int height)
        {
            Util.SafeFolder(dir);
            string prefs=Path.Combine(dir,"preferences.cfg"),binds=Path.Combine(dir,"controls.cfg");
            Util.Check(!Directory.Exists(prefs) && !Directory.Exists(binds),"Invalid profile path");
            Reference(ReadExisting(prefs),width,height,german);
            string prior=ReadExisting(binds);
            Util.Check(prior==null || prior.TrimStart().StartsWith("version=2\n",StringComparison.Ordinal) ||
                prior.StartsWith("version=2\r\n",StringComparison.Ordinal),"Unsupported controls.cfg");
            return Util.T("Profil geprüft. ","Profile checked. ")+dir;
        }
        internal static string ApplyReference(Settings s,bool stock,bool german,int width,int height)
        {
            string dir=PortDir(s,stock);
            return WriteProfile(dir,3,120,true,true,original=>Reference(original,width,height,german));
        }
        public static string Apply(Settings s,int preset,int fps,bool controls,bool invert)
        {
            Launch.ValidateProfile(s);
            Util.Check(controls || preset!=0,Util.T("Zuerst ein Profil oder eine Steuerung auswählen.","Select graphics or control settings first."));
            return WriteProfile(Util.Full(s.Profile),preset,fps,controls,invert,null);
        }
        static string WriteProfile(string dir,int preset,int fps,bool controls,bool invert,Func<string,string> custom)
        {
            Util.SafeFolder(dir);
            string prefs=Path.Combine(dir,"preferences.cfg"),binds=Path.Combine(dir,"controls.cfg");
            string old=ReadExisting(prefs),newText=custom==null?Patch(old,preset,controls,invert,fps):custom(old);
            var change=new Dictionary<string,string>();
            if(newText!=old)change.Add(prefs,newText);
            if(controls)
            {
                string prior=ReadExisting(binds);
                Util.Check(prior==null || prior.TrimStart().StartsWith("version=2\n",StringComparison.Ordinal) ||
                    prior.StartsWith("version=2\r\n",StringComparison.Ordinal),"Unsupported controls.cfg");
                string value=Modern.Replace("\r","")+"\n";
                if(value!=prior)change.Add(binds,value);
            }
            return Save(dir,change);
        }
        static string Save(string dir,Dictionary<string,string> change)
        {
            if(change.Count==0)return Util.T("Einstellungen bereits aktiv.","Settings already active.");
            string suffix=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff",Util.Inv)+"-"+Guid.NewGuid().ToString("N").Substring(0,8);
            string backup=Path.Combine(dir,"Backups",suffix);
            Util.SafeFolder(backup); Directory.CreateDirectory(backup);Util.SafeFolder(backup);
            var files=new List<string>();
            var temp=new List<string>();
            try
            {
                foreach(var pair in change)
                {
                    string target=pair.Key;
                    string path=Path.Combine(backup,Path.GetFileName(target)+".new");
                    using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
                    using(var w=new StreamWriter(f,new UTF8Encoding(false)))w.Write(pair.Value);
                    temp.Add(path);
                    if(File.Exists(target))
                    {
                        ReadExisting(target);
                        File.Replace(path,target,Path.Combine(backup,Path.GetFileName(target)));
                    }
                    else File.Move(path,target);
                    files.Add(target);
                }
            }
            catch
            {
                foreach(string dest in files)
                {
                    string original=Path.Combine(backup,Path.GetFileName(dest));
                    if(File.Exists(original))File.Replace(original,dest,null);
                    else if(File.ReadAllText(dest)==change[dest])File.Delete(dest);
                }
                throw;
            }
            finally {foreach(string f in temp)if(File.Exists(f))File.Delete(f);}
            return Directory.EnumerateFiles(backup).Any()?
                Util.T("Gesichert unter ","Backup in ")+@"Backups\"+suffix:
                Util.T("Neues Profil angelegt.","New profile created.");
        }
    }
}
