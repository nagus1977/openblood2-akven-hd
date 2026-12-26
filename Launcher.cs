// Portable Windows front end. All dialogs are local except for an explicit
// GitHub version lookup. The default installation is entirely offline.
using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;

[assembly: AssemblyTitle("OpenBlood2 HD")]
[assembly: AssemblyProduct("OpenBlood2 HD")]
[assembly: AssemblyDescription("Independent Blood II texture converter and launcher")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]
[assembly: AssemblyCopyright("Copyright 2026 nagus1977 · MIT")]

namespace BloodHD
{
    internal static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            UserChoices settings=null;
            string error="";
            try { settings=UserChoices.Read(UserChoices.Location); }
            catch(Exception e) { error=e.Message; }
            if(settings==null)
            {
                settings=new UserChoices();
                try { settings.Paths=Discovery.Detect(AppDomain.CurrentDomain.BaseDirectory); }
                catch(Exception e) { error=e.Message; }
            }
            Util.German=settings.German;
            bool restart;
            do {
                using(var form=new Launcher(settings,error)){
                    Application.Run(form); restart=form.ChangeLanguage;
                }
                error="";
            } while(restart);
        }
    }

    internal sealed class Tile : Button
    {
        public bool Accent,Selected,Navigation;
        bool hover;
        public Tile()
        {
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
            Cursor=Cursors.Hand;DoubleBuffered=true;UseVisualStyleBackColor=false;
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            var bg=Accent?Launcher.Wine:Selected?Color.FromArgb(251,233,235):Color.White;
            var fg=Accent?Color.White:Selected?Launcher.Wine:Launcher.Ink;
            if(Navigation)bg=Color.White;
            if(Enabled && hover)bg=Accent?Color.FromArgb(143,20,45):Color.FromArgb(250,238,240);
            if(!Enabled){bg=Launcher.Pale;fg=Launcher.Grey;}
            g.Clear(bg);
            if(Navigation)
            {
                g.DrawLine(Pens.Gainsboro,0,Height-1,Width,Height-1);
                if(Selected)using(var b=new SolidBrush(Launcher.Wine))g.FillRectangle(b,0,Height-3,Width,3);
            }
            else using(var p=new Pen(Selected||Accent?Launcher.Wine:Color.FromArgb(212,213,218)))
                g.DrawRectangle(p,0,0,Width-1,Height-1);
            TextRenderer.DrawText(g,Text,Font,ClientRectangle,fg,TextFormatFlags.NoPrefix|TextFormatFlags.HorizontalCenter|
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
            if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-4,-4),fg,bg);
        }
    }

    internal sealed class Segments : Panel
    {
        readonly List<Tile> items = new List<Tile>();
        public event EventHandler SelectedIndexChanged;
        int selected=-1;
        public void Add(Tile tile)
        {
            int id=items.Count;items.Add(tile);
            tile.Click+=delegate { SelectedIndex=id; };
        }
        public string SelectedItem { get {return items[selected].Text;} }
        public int SelectedIndex
        {
            get {return selected;}
            set {
                if(value==selected)return;
                Util.Check(value>=0 && value<items.Count,"Selected option");
                selected=value;
                for(int i=0;i<items.Count;i++){
                    var t=items[i];t.Selected=i==value;t.Invalidate();
                    t.AccessibleName=t.Text+(t.Selected?Util.T(" · aktiv"," · selected"):"");
                }
                if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);
            }
        }
    }

    internal sealed class Launcher : Form
    {
        internal static readonly Color Ink=Color.FromArgb(36,34,41),Grey=Color.FromArgb(86,88,100),
            Wine=Color.FromArgb(162,27,54),Pale=Color.FromArgb(246,246,248),Good=Color.FromArgb(15,107,76);
        static readonly string[] VersionsDe={"OpenBlood2 HD","OpenBlood2","Blood II HD","Blood II"};
        static readonly string[] VersionsEn={"OpenBlood2 HD","OpenBlood2","Blood II HD","Blood II"};
        readonly UserChoices choices;
        internal bool ChangeLanguage;
        readonly ToolTip tips=new ToolTip();
        readonly List<Font> fonts=new List<Font>();
        internal readonly Panel[] Pages=new Panel[5];
        readonly Tile[] nav=new Tile[5];
        readonly TextBox[] paths=new TextBox[5];
        Tile baseGame,nightmares,launch,abort;
        Segments editions,graphics,rate;
        CheckBox addon,details,menu,modern,invert,updates;
        Label info,profile,saves,status;
        ProgressBar bar;
        Panel content,body;
        float scale;
        int page;
        bool busy,updating;
        CancellationTokenSource cancellation;
        readonly string[] names;
        string T(string de,string en){return Util.T(de,en);}
        int U(int x){return (int)Math.Round(x*scale);}
        Font Face(float size,bool bold=false)
        {
            var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point);
            fonts.Add(f);return f;
        }
        TControl Put<TControl>(Control parent,TControl c,int x,int y,int w,int h) where TControl:Control
        {
            c.SetBounds(U(x),U(y),U(w),U(h));
            parent.Controls.Add(c);return c;
        }
        Label Caption(Control parent,string text,int x,int y,int w,int h=25,float size=10,bool bold=false)
        {
            return Put(parent,new Label{Text=text,UseMnemonic=false,ForeColor=bold?Ink:Grey,
                Font=Face(size,bold),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,BackColor=Color.Transparent},x,y,w,h);
        }
        Tile ButtonAt(Control parent,string label,int x,int y,int w,int h,Action action,bool accent=false)
        {
            Tile t=Put(parent,new Tile{Text=label,AccessibleName=label,Font=Face(10,true),Accent=accent},x,y,w,h);
            t.Click+=delegate { try{action();}catch(Exception e){Error(e);} };
            return t;
        }
        Segments Choices(Control parent,string label,int x,int y,int w,string[] options,int selected)
        {
            var c=Put(parent,new Segments{AccessibleName=label,BackColor=Color.White},x,y,w,37);
            int step=(w+6)/options.Length;
            for(int i=0;i<options.Length;i++){
                var tile=ButtonAt(c,options[i],step*i,0,(i+1==options.Length?w-i*step:step-6),37,delegate{});
                c.Add(tile);
            }
            c.SelectedIndex=selected;return c;
        }
        CheckBox CheckAt(Control p,string label,int x,int y,int w,bool value)
        {
            return Put(p,new CheckBox{Text=label,Checked=value,ForeColor=Ink,Font=Face(10),UseMnemonic=false},x,y,w,27);
        }
        void Header(Panel p,string title,string hint)
        {
            Caption(p,title,28,12,616,34,15,true);
            Caption(p,hint,29,46,621,35,9.5f);
        }
        internal Launcher(UserChoices opts,string error)
        {
            choices=opts;
            names=new[]{T("Spielen","Play"),T("HD einrichten","HD setup"),T("Grafik & Tasten","Graphics & keys"),"Windows 11",T("Info","About")};
            Text="OpenBlood2 HD  ·  "+Updates.VersionText;BackColor=Color.White;
            StartPosition=FormStartPosition.CenterScreen;
            AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;AutoScroll=true;DoubleBuffered=true;
            using(var g=CreateGraphics())scale=Math.Max(1f,g.DpiX/96f);
            ClientSize=new Size(Math.Min(U(680),Screen.PrimaryScreen.WorkingArea.Width-36),
                Math.Min(U(650),Screen.PrimaryScreen.WorkingArea.Height-U(55)));
            Font=Face(10);
            content=Put(this,new Panel{BackColor=Color.White},0,0,680,650);
            var head=Put(content,new Panel{BackColor=Ink},0,0,680,78);
            head.Paint+=delegate(object sender,PaintEventArgs e){
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                using(var brush=new SolidBrush(Color.FromArgb(216,53,76)))
                for(int i=0;i<2;++i){
                    int x=28+17*i;
                    e.Graphics.FillPolygon(brush,new[]{new Point(U(x+8),U(20)),new Point(U(x+21),U(20)),
                        new Point(U(x+12),U(58)),new Point(U(x-1),U(58))});
                }
            };
            Caption(head,"OpenBlood2 HD",82,7,405,38,19,true).ForeColor=Color.White;
            Caption(head,"AKVEN 1.4    /    OPENBLOOD2 0.7.0    /    v2.0.0",84,43,438,23,9).ForeColor=Color.FromArgb(221,219,223);
            var lang=ButtonAt(head,Util.German?"EN":"DE",590,21,62,35,SwitchLanguage);
            lang.AccessibleName=T("Switch to English","Auf Deutsch umstellen");
            body=Put(content,new Panel{BackColor=Color.White},0,78,680,495);
            for(int i=0;i<Pages.Length;i++){
                int k=i;
                int[] left={0,104,248,405,558,680};
                nav[k]=ButtonAt(body,names[k],left[k],0,left[k+1]-left[k],47,()=>SelectPage(k));
                nav[k].Navigation=true;
                Pages[k]=Put(body,new Panel{BackColor=Color.White,Visible=false},0,47,680,448);
            }
            BuildPlay();BuildSetup();BuildPreferences();BuildWindows();BuildAbout();
            var foot=Put(content,new Panel{BackColor=Pale},0,573,680,77);
            bar=Put(foot,new ProgressBar{Minimum=0,Maximum=100,Value=0,AccessibleName=T("Fortschritt","Progress")},0,0,680,7);
            status=Caption(foot,"",28,13,507,55,9.5f);
            abort=ButtonAt(foot,T("Abbrechen","Cancel"),543,23,109,34,()=>{if(cancellation!=null)cancellation.Cancel();});
            abort.Visible=false;
            var save=ButtonAt(foot,T("Speichern","Save"),543,23,109,34,()=>{SaveChoices();Note(0,T("Auswahl gespeichert. Deine Spielstände bleiben unverändert.","Selection saved. Your game saves are unchanged."));});
            abort.BringToFront();
            save.AccessibleDescription=T("Nur die Auswahl des Starters speichern","Save launcher choices only");
            SelectPage(Discovery.Port(opts.Paths.Port) && Discovery.Game(opts.Paths.Game)?0:1);
            Note(0,String.IsNullOrEmpty(error)?T("Programm und Archive werden vor jedem Start geprüft.","The executable and selected overlays are verified at launch."):error);
            FormClosing+=delegate(object sender,FormClosingEventArgs e){
                if(busy){e.Cancel=true;if(cancellation!=null)cancellation.Cancel();}
            };
            Shown+=delegate {
                if(choices.CheckUpdates && choices.LastChecked<DateTime.UtcNow.AddDays(-1).Ticks)QueryUpdate();
            };
        }

        void BuildPlay()
        {
            var p=Pages[0];
            Header(p,T("Kampagne wählen","Choose a campaign"),T("HD-Port, Standard-Port und Original nutzen getrennte Profile.","HD, stock OpenBlood2 and the original game use separate profiles."));
            baseGame=ButtonAt(p,"The Chosen",28,86,298,47,()=>Choose(false));
            nightmares=ButtonAt(p,"The Nightmare Levels",336,86,316,47,()=>Choose(true));
            Caption(p,T("Spielversion","Edition"),28,146,610,23,10,true);
            editions=Choices(p,T("Spielversion","Edition"),28,174,624,Util.German?VersionsDe:VersionsEn,choices.Mode);
            editions.SelectedIndexChanged+=delegate{choices.Mode=editions.SelectedIndex; RefreshPlay();};
            var statusPanel=Put(p,new Panel{BackColor=Pale},28,220,624,125);
            info=Caption(statusPanel,"",16,7,590,32,10,true);
            profile=Caption(statusPanel,"",16,41,590,31,9.5f);
            saves=Caption(statusPanel,"",16,73,590,46,9.5f);
            ButtonAt(p,T("HD einrichten","HD setup"),28,370,174,47,()=>SelectPage(1));
            ButtonAt(p,T("Dateien prüfen","Verify files"),212,370,186,47,()=>Play(false));
            launch=ButtonAt(p,T("Spiel starten","Play"),410,370,242,47,()=>Play(true),true);
        }

        void BuildSetup()
        {
            var p=Pages[1];
            Caption(p,T("Ordner und HD-Archive","Folders and HD archives"),28,10,428,39,14,true);
            ButtonAt(p,T("Automatisch suchen","Auto-detect"),463,13,189,34,Detect);
            string[] labels={T("OpenBlood2","OpenBlood2"),"Blood II","Akven 1.4",T("HD-Ausgabe","HD output"),T("HD-Profil","HD profile")};
            for(int i=0;i<5;i++)
            {
                int k=i,y=59+40*i;
                Caption(p,labels[k],28,y,116,29,9.5f,true);
                paths[k]=Put(p,new TextBox{Font=Face(9.5f),AccessibleName=labels[k]},149,y+2,450,28);
                var pick=ButtonAt(p,"…",606,y,46,29,()=>Pick(k));
                pick.AccessibleName=labels[k]+T(" auswählen"," · choose folder");
                paths[k].Leave+=delegate{FillDependent(k);};
            }
            addon=CheckAt(p,T("Nightmares einrichten","Include Nightmares"),28,261,283,choices.Paths.ExtraMaps);
            details=CheckAt(p,T("Höhere Details auf 19 Karten","Extra detail on 19 maps"),321,261,338,choices.Paths.Detail);
            menu=CheckAt(p,T("Akven-Menü anpassen · benötigt HD-MENU.REZ","Adapt Akven menus · requires HD-MENU.REZ"),28,293,624,choices.Paths.Menu);
            Caption(p,T("Bis zu 1,3 GB freier Speicher. Gültige Archive werden wiederverwendet.",
                "Allow up to 1.3 GB. Existing verified archives are reused."),28,325,624,32,9);
            ButtonAt(p,T("Nur prüfen","Check inputs"),28,370,170,47,()=>Install(true));
            ButtonAt(p,T("Spielauswahl","Back to play"),208,370,182,47,()=>SelectPage(0));
            ButtonAt(p,T("HD-Archive erstellen","Build HD archives"),400,370,252,47,()=>Install(false),true);
            WriteForm(choices.Paths);
        }
        void BuildPreferences()
        {
            var p=Pages[2];
            Header(p,T("Dein HD-Profil","Your HD profile"),T("Optional für OpenBlood2 HD. Bestehende Einstellungen werden vor Änderungen gesichert.",
                "Optional for OpenBlood2 HD. Existing settings are backed up before changes."));
            graphics=Choices(p,T("Grafik","Graphics"),28,87,624,new[]{
                T("Beibehalten","Keep settings"),T("Leistung","Performance"),T("Ausgewogen","Balanced"),T("Hoch","High")},0);
            var hint=Caption(p,"",28,126,625,27,9.5f);
            Caption(p,T("FPS-Limit","FPS limit"),28,158,98,37,10,true);
            rate=Choices(p,"FPS",122,158,530,new[]{"60","90","120","144","165","240","∞"},2);
            Action describe=delegate {
                rate.Enabled=graphics.SelectedIndex!=0;
                hint.Text=new[]{
                    T("Aktuelle Grafik beibehalten. Das FPS-Limit bleibt unverändert.","Keep graphics settings, including the current FPS limit."),
                    T("FXAA · Standardbeleuchtung · ohne Normal Maps und Reflexionen","FXAA · Standard lighting · No normal maps or reflections"),
                    T("2× MSAA · Normal Maps · dezente Umgebungsverdeckung und Reflexionen","2× MSAA · Normal maps · Low ambient occlusion and reflections"),
                    T("4× MSAA · Normal Maps · hohe Umgebungsverdeckung und Reflexionen","4× MSAA · Normal maps · High ambient occlusion and reflections")
                }[graphics.SelectedIndex];
            };
            graphics.SelectedIndexChanged+=delegate{describe();};describe();
            modern=CheckAt(p,T("Moderne FPS-Steuerung übernehmen","Apply modern FPS controls"),28,202,392,false);
            invert=CheckAt(p,T("Y-Achse invertieren","Invert Y axis"),430,202,223,false);
            invert.Enabled=false;modern.CheckedChanged+=delegate{invert.Enabled=modern.Checked;};
            var keys=Put(p,new Panel{BackColor=Pale},28,238,624,97);
            Caption(keys,T("WASD   Bewegen       Umschalt   Rennen       Strg / Leertaste   Springen",
                "WASD   Move       Shift   Run       Ctrl / Space   Jump"),14,6,595,27,9.5f,true);
            Caption(keys,T("C   Ducken       E   Benutzen       G   Greifen       Mausrad   Waffen",
                "C   Crouch       E   Use       G   Grab       Wheel   Weapons"),14,34,595,27,9.5f);
            Caption(keys,T("Maus links / rechts   Schießen / alternatives Feuer","Left / right mouse   Fire / alternate fire"),14,62,595,27,9.5f);
            Caption(p,T("Speicherstände bleiben unberührt.","Saves remain untouched."),28,373,316,40,9.5f);
            ButtonAt(p,T("Im HD-Profil anwenden","Apply to HD profile"),357,370,295,47,Apply,true);
        }
        Segments winTarget;
        Panel winClassic,winPort;
        CheckBox winDe,includeAkven,superSample;
        Label patchLabel;
        string patchFolder="";
        void BuildWindows()
        {
            var p=Pages[3];
            Header(p,T("Windows 11 · Referenzprofil","Windows 11 · Reference profile"),
                T("Verwendet die Bildschirmauflösung. Änderungen erst nach Bestätigung.",
                  "Uses the current display size. Changes require confirmation."));
            winTarget=Choices(p,T("Ziel","Target"),28,87,624,new[]{"Blood II", "OpenBlood2 HD",T("OpenBlood2 · Standard","OpenBlood2 · Stock")},0);
            winClassic=Put(p,new Panel{BackColor=Pale},28,137,624,176);
            Caption(winClassic,T("Direct3D 12   /   8× MSAA   /   16× AF   /   60 FPS   /   InputRate 16",
                "Direct3D 12   /   8× MSAA   /   16× AF   /   60 FPS   /   InputRate 16"),14,6,598,28,10,true);
            superSample=CheckAt(winClassic,T("Alternativ 2× je Achse · 5K bei 1440p, ohne MSAA",
                "Optional 2× per axis · 5K at 1440p, no MSAA"),14,37,600,false);
            includeAkven=CheckAt(winClassic,T("Akven 1.4 prüfen und fehlende Archive nach Custom kopieren",
                "Check Akven 1.4 and copy missing archives to Custom"),14,66,600,false);
            Caption(winClassic,T("Fehlende Fixes nur aus eigenen, vorab geprüften Dateien ergänzen.",
                "Supply only previously scanned files for any missing fixes."),14,96,600,26,9.5f);
            ButtonAt(winClassic,T("Patch-Ordner …","Patch folder …"),14,126,150,37,ChoosePatchSource);
            patchLabel=Caption(winClassic,"",175,124,352,40,9);
            ButtonAt(winClassic,T("Leeren","Clear"),535,126,76,37,()=>{patchFolder="";PatchLabel();});
            PatchLabel();
            winPort=Put(p,new Panel{BackColor=Pale,Visible=false},28,137,624,176);
            Caption(winPort,"Vulkan   /   Enhanced High   /   4× MSAA   /   120 FPS   /   VSync "+T("aus","off"),14,8,596,27,10,true);
            Caption(winPort,T("Randlos · Normal Maps · Bloom · neutrale Tonwerte · AO und Reflexionen hoch",
                "Borderless · Normal maps · Bloom · Neutral tone map · High AO and reflections"),14,41,598,40,9.5f);
            Caption(winPort,T("Maus invertiert · Empfindlichkeit 150 · WASD · Strg / Leertaste · C · Umschalt",
                "Inverted mouse · Sensitivity 150 · WASD · Ctrl / Space · C · Shift"),14,83,598,35,9.5f);
            Caption(winPort,T("Sichtfeld 90° · Untertitel an · Ton 50 · Musik 35 · eigene Tasten werden ersetzt",
                "90° field of view · Subtitles on · Sound 50 · Music 35 · Replaces custom bindings"),14,121,598,45,9.5f);
            winDe=CheckAt(p,T("Deutsche Maustasten im Original","German mouse names in the original game"),
                28,324,624,System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="de");
            winTarget.SelectedIndexChanged+=delegate{
                bool classic=winTarget.SelectedIndex==0;
                winClassic.Visible=classic;winPort.Visible=!classic;
                winDe.Text=classic?T("Deutsche Maustasten im Original","German mouse names in the original game"):
                    T("Deutsche Spielsprache · sonst Englisch","German game language · otherwise English");
            };
            ButtonAt(p,T("Radeon-Tipps","Radeon tips"),28,370,167,47,RadeonHelp);
            ButtonAt(p,T("Nur prüfen","Check only"),205,370,159,47,()=>PrepareWindows(false));
            ButtonAt(p,T("Prüfen und einrichten","Check and apply"),374,370,278,47,()=>PrepareWindows(true),true);
        }
        void PatchLabel()
        {
            patchLabel.Text=patchFolder.Length==0?T("Patches im Spielordner","Patches in game folder"):patchFolder;
            tips.SetToolTip(patchLabel,patchLabel.Text);
        }
        void ChoosePatchSource()
        {
            using(var dlg=new FolderBrowserDialog()){
                dlg.ShowNewFolderButton=false;
                dlg.Description=T("Geprüfte Dateien von Dege, dgVoodoo2 (x86) und Wobak gemeinsam in einem Ordner auswählen.",
                    "Select a folder with scanned files from Dege, dgVoodoo2 (x86) and Wobak.");
                if(dlg.ShowDialog(this)==DialogResult.OK){patchFolder=dlg.SelectedPath;PatchLabel();}
            }
        }
        void RadeonHelp()
        {
            MessageBox.Show(this,T(
                "AMD Software → Gaming → Spiele → Client.exe (Originalspiel)\n\n"+
                "FreeSync ein, falls unterstützt. Radeon Image Sharpening 2 auf 20 %. Texturfilterqualität Hoch. AA der Anwendung überlassen. 16× AF kommt aus dgVoodoo.\n\n"+
                "RSR, Anti-Lag, Chill, AFMF und Enhanced Sync aus. Globale Einstellungen beibehalten. Die Optionen hängen von Treiber und Anzeige ab.\n\n"+
                "Zurück zum vorherigen Referenzzustand mit FreeSync auf AMD optimiert, Bildschärfung aus und Texturfilterqualität Standard.",
                "AMD Software → Gaming → Games → Client.exe (original game)\n\n"+
                "Enable FreeSync if supported. Set Radeon Image Sharpening 2 to 20% and texture filtering quality to High. Use application AA. dgVoodoo supplies 16× AF.\n\n"+
                "Keep RSR, Anti-Lag, Chill, AFMF and Enhanced Sync off. Leave global settings alone. Availability depends on your driver and display.\n\n"+
                "Previous reference values were AMD Optimized for FreeSync, sharpening off and Standard texture filtering quality."),
                T("Radeon · nur Hinweise","Radeon · guidance only"),MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        void PrepareWindows(bool apply)
        {
            ReadForm();
            var s=choices.Paths.Copy();
            var screen=Screen.FromControl(this).Bounds;
            bool de=winDe.Checked;
            Util.Check(!Launch.Running(),T("Spiel zuerst beenden.","Close the game first."));
            if(winTarget.SelectedIndex!=0)
            {
                bool stock=winTarget.SelectedIndex==2;
                string dir=Presets.PortDir(s,stock);
                string verify=Presets.CheckReference(dir,de,screen.Width,screen.Height);
                if(!apply){Note(100,verify);return;}
                string msg=(stock?T("OpenBlood2-Standardprofil","Stock OpenBlood2 profile"):"OpenBlood2 HD")+
                    "\n"+dir+"\n\n"+screen.Width+" × "+screen.Height+T(" · 120 FPS · Maus invertiert"," · 120 FPS · inverted mouse")+
                    T("\n\nGrafik, Sprache, Ton und gesamte Tastenbelegung ersetzen? Bestehende Dateien werden unter Backups gesichert.",
                      "\n\nReplace video, language, sound and the whole binding map? Existing files will be saved in Backups.");
                if(MessageBox.Show(this,msg,Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                Util.Check(!Launch.Running(),T("Spiel zuerst beenden.","Close the game first."));
                string result=Presets.ApplyReference(s,stock,de,screen.Width,screen.Height);
                Note(100,result);return;
            }
            var classic=new ClassicSetup(s,patchFolder,includeAkven.Checked,de,superSample.Checked,screen.Width,screen.Height);
            Work(classic.Check,delegate{
                var files=classic.Files;
                if(files.Length==0){Note(100,T("Das Profil ist bereits aktiv.","Profile already active."));return;}
                string list=String.Join("\n",files);
                string msg=classic.Target+"\n"+screen.Width+" × "+screen.Height+"\n\n"+list+
                    T("\n\nBisherige Konfiguration und ein ersetzter Client werden unter Blood2-HD-Backups gesichert. Nur bereits geprüfte Patch-Dateien verwenden.",
                      "\n\nExisting configuration and a replaced client are backed up in Blood2-HD-Backups. Only use previously scanned patch files.");
                if(!apply){MessageBox.Show(this,msg,Text,MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
                msg+=T("\n\nNur die aufgeführten Dateien ändern? Die Spielstände bleiben erhalten.",
                    "\n\nApply only the changes listed above? Saves stay in place.");
                if(MessageBox.Show(this,msg,Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                BeginInvoke(new Action(delegate{
                    string result="";
                    Work((report,token)=>{result=classic.Apply(report,token);},
                        delegate{Note(100,T("Fertig. Sicherung in ","Done. Backup in ")+result);});
                }));
            });
        }
        void BuildAbout()
        {
            var p=Pages[4];
            Header(p,T("Offline-Konverter und Starter","Offline converter and launcher"),T("Unabhängiges Fanprojekt für Blood II 2.1 · MIT-Lizenz für den eigenen Quelltext.",
                "Independent fan project for Blood II 2.1 · Original code under the MIT license."));
            Caption(p,T("1    OpenBlood2 und Blood II mit eigenen Spieldaten bereitstellen.",
                "1    Prepare OpenBlood2 and your own Blood II game files."),28,82,625,36,10,true);
            Caption(p,T("2    Akvens Paket entpacken und den Ordner mit HD-TEX und HD-SKINS wählen.",
                "2    Extract Akven’s pack and choose the folder with HD-TEX and HD-SKINS."),28,122,625,38,10,true);
            Caption(p,T("3    HD-Archive erstellen, Kampagne wählen und eine neue Partie starten.",
                "3    Build the HD archives, choose a campaign and start a new game."),28,164,625,38,10,true);
            updates=CheckAt(p,T("Beim Öffnen höchstens einmal täglich auf GitHub nach Updates suchen",
                "Check GitHub at startup at most once per day"),28,226,625,choices.CheckUpdates);
            Caption(p,T("Nur Versionsabfrage. Keine automatischen Downloads oder Installationen.",
                "Version lookup only. No automatic downloads or installations."),28,258,622,43,9.5f);
            ButtonAt(p,T("Jetzt prüfen","Check now"),28,311,175,40,QueryUpdate);
            ButtonAt(p,T("Projekt auf GitHub","Project on GitHub"),214,311,204,40,()=>OpenPage(false));
            ButtonAt(p,T("Aktuelle Version","Latest release"),429,311,223,40,()=>OpenPage(true));
            Caption(p,T("Danke an Akven und das OpenBlood2-Team. Spiel und Mod sind separat erforderlich.",
                "Thanks to Akven and the OpenBlood2 team. Game and mod required separately."),28,370,620,54,9.5f);
        }

        void WriteForm(Settings opts)
        {
            string[] values={opts.Port,opts.Game,opts.Pack,opts.Output,opts.Profile};
            for(int i=0;i<paths.Length;i++){
                paths[i].Text=values[i]??"";paths[i].Tag=paths[i].Text;
                tips.SetToolTip(paths[i],paths[i].Text);
            }
            addon.Checked=opts.ExtraMaps;menu.Checked=opts.Menu;details.Checked=opts.Detail;
        }
        void ReadForm()
        {
            string[] p=paths.Select(b=>b.Text.Trim().Trim('"')).ToArray();
            foreach(string path in p)Util.Check(path=="" || Discovery.Local(path),
                T("Bitte vollständige lokale Pfade verwenden.","Enter full local paths."));
            choices.Paths=new Settings{Port=p[0],Game=p[1],Pack=p[2],Output=p[3],Profile=p[4],
                ExtraMaps=addon.Checked,Detail=details.Checked,Menu=menu.Checked};
            choices.CheckUpdates=updates.Checked;choices.German=Util.German;choices.Mode=editions.SelectedIndex;
        }
        void SaveChoices()
        {
            ReadForm();choices.Save(UserChoices.Location);
        }
        void Detect()
        {
            var found=Discovery.Detect(AppDomain.CurrentDomain.BaseDirectory);
            WriteForm(found);ReadForm();
            Note(0,Discovery.Port(found.Port)&&Discovery.Game(found.Game)&&Discovery.Pack(found.Pack)?
                T("Ordner erkannt. Bitte die Auswahl prüfen.","Folders detected. Check the selection."):
                T("Fehlende Ordner mit … auswählen. Die Auswahl wird erst beim Speichern übernommen.",
                  "Choose any missing folders with … and save when ready."));
        }
        void Pick(int k)
        {
            using(var dlg=new FolderBrowserDialog())
            {
                dlg.Description=paths[k].AccessibleName;
                dlg.ShowNewFolderButton=k>=3;
                if(Discovery.Local(paths[k].Text) && Directory.Exists(paths[k].Text)) dlg.SelectedPath=paths[k].Text;
                if(dlg.ShowDialog(this)==DialogResult.OK){paths[k].Text=dlg.SelectedPath;FillDependent(k);}
            }
        }
        void FillDependent(int k)
        {
            try
            {
                string folder=paths[k].Text.Trim().Trim('"');
                if(!Discovery.Local(folder) || folder==(string)paths[k].Tag)return;
                string old=(string)paths[k].Tag;
                paths[k].Tag=folder;tips.SetToolTip(paths[k],folder);
                if(k==0){
                    var data=Discovery.ConfigGame(folder);
                    if(data.Length>0 && !Discovery.Game(paths[1].Text)){paths[1].Text=data;FillDependent(1);}
                    if(paths[3].Text=="" || paths[3].Text==Discovery.Combine(old,"HD")){
                        paths[3].Text=Path.Combine(folder,"HD");FillDependent(3);
                    }
                }
                if(k==1){
                    if(!Discovery.Pack(paths[2].Text) || paths[2].Text==Discovery.Combine(old,"Custom"))
                    {paths[2].Text=Discovery.PackFor(folder,AppDomain.CurrentDomain.BaseDirectory);FillDependent(2);}
                    addon.Checked=Discovery.Has(folder,"BLOOD2NM.REZ");
                }
                if(k==3){
                    string previous=paths[4].Text;
                    if(previous=="" || previous==Discovery.Combine(old,"Profil") || previous==Discovery.Combine(old,"Profile")){
                        paths[4].Text=Discovery.ProfileFor(folder);paths[4].Tag=paths[4].Text;
                    }
                    details.Checked=Discovery.Has(folder,Known.Detail.Name);
                    menu.Checked=Discovery.Has(folder,Known.MenuOut.Name);
                }
            }
            catch(Exception e){Note(0,e.Message);}
        }
        void SwitchLanguage()
        {
            if(busy || updating)return;
            ReadForm();choices.German=!Util.German;Util.German=choices.German;
            ChangeLanguage=true;Close();
        }
        internal void SelectPage(int selected)
        {
            if(busy)return;
            if(page==1 && selected!=1) ReadForm();
            page=selected;
            for(int i=0;i<Pages.Length;i++){
                nav[i].Selected=i==selected;
                nav[i].Invalidate();
                Pages[i].Visible=i==selected;
            }
            if(selected==0)RefreshPlay();
            if(selected==2){
                try{
                    string f=Discovery.Combine(choices.Paths.Profile,"preferences.cfg");
                    if(File.Exists(f) && new FileInfo(f).Length<131072 && !modern.Checked)
                        invert.Checked=File.ReadAllLines(f).Contains("invert_y=1");
                } catch(IOException){} catch(UnauthorizedAccessException){}
            }
        }
        void Choose(bool nm){choices.Expansion=nm;RefreshPlay();}
        bool Missing(Settings s)
        {
            var need=s.Copy();need.ExtraMaps=choices.Expansion;
            return need.Expected().Any(f=>!Discovery.Has(s.Output,f.Name));
        }
        void RefreshPlay()
        {
            if(launch==null)return;
            var s=choices.Paths;
            bool hd=choices.Mode==0,classic=choices.Mode>=2,nm=choices.Expansion;
            baseGame.Selected=!nm;nightmares.Selected=nm;
            baseGame.Invalidate();nightmares.Invalidate();
            bool game=Discovery.Game(s.Game),port=classic?Discovery.Has(s.Game,"Client.exe"):Discovery.Port(s.Port);
            bool nmOk=!nm || Discovery.Has(s.Game,"BLOOD2NM.REZ");
            bool missing=hd && Missing(s);
            bool choose=hd && String.IsNullOrWhiteSpace(s.Profile);
            bool fix=!game || !port || !nmOk || missing || choose;
            info.Text=!game?T("Spielordner fehlt","Missing game folder"):!port?
                T("Programmordner prüfen","Check the application folder"):!nmOk?T("Nightmares ist nicht installiert","Nightmares is missing"):
                choose?T("HD-Profil auswählen","Choose an HD profile"):
                missing?T("HD-Archive für diese Auswahl fehlen","HD archives missing for this selection"):
                choices.Mode==3?T("Originalspiel mit Breitbild-Patch und Originaltexturen","Original game with widescreen patch and stock textures"):
                classic?T("Originalspiel mit Akven 1.4 und Breitbild-Patch","Original game with Akven 1.4 and widescreen patch"):
                hd?(T("HD-Archive vorhanden","HD archives found")+(s.Detail?T("  ·  Mehr Details","  ·  Extra detail"):"")+(s.Menu?T("  ·  Akven-Menü","  ·  Akven menus"):"")):
                T("OpenBlood2 0.7.0 mit Originaltexturen","OpenBlood2 0.7.0 with original textures");
            info.ForeColor=fix?Wine:Good;
            profile.Text=hd?T("Profil   ","Profile   ")+s.Profile:classic?
                T("Spielstände im Originalordner · Blood II\\Save","Original save folder · Blood II\\Save"):
                T("Bisheriges OpenBlood2-Standardprofil","Existing OpenBlood2 default profile");
            tips.SetToolTip(profile,profile.Text);
            saves.Text=nm && !classic?T("In OpenBlood2 0.7.0 ist Speichern in Nightmares deaktiviert.\nIm Einzelspielermenü NIGHTMARES wählen.",
                "Nightmares cannot save in OpenBlood2 0.7.0.\nSelect NIGHTMARES in the single-player menu."):
                T("Speichern möglich. Für bestehende Spielstände dieselbe Version verwenden.",
                "Saving available. Use the same edition for existing saves.");
            saves.ForeColor=nm && !classic?Wine:Grey;
            launch.Text=fix?T("Zur Einrichtung","Open setup"):T("Spiel starten","Play");
            launch.AccessibleName=launch.Text;
        }
        void Note(int value,string text)
        {
            if(IsDisposed || Disposing)return;
            bar.Value=Math.Max(0,Math.Min(100,value));
            status.Text=text;status.ForeColor=Grey;tips.SetToolTip(status,text);
            status.AccessibleName=text;
        }
        void Error(Exception e)
        {
            string text=e.Message;
            if(e is UnauthorizedAccessException)text=T("Kein Schreibzugriff. Wähle einen eigenen HD-Ordner.\n",
                "Access denied. Choose a writable HD folder.\n")+text;
            Note(0,text);status.ForeColor=Wine;
            MessageBox.Show(this,text,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
        async void Work(Action<Action<int,string>,CancellationToken> job,Action success)
        {
            if(busy)return;
            busy=true;body.Enabled=false;abort.Visible=true;abort.BringToFront();
            cancellation=new CancellationTokenSource();
            var token=cancellation.Token;
            var progress=new Progress<KeyValuePair<int,string>>(p=>{if(busy)Note(p.Key,p.Value);});
            var reporter=(IProgress<KeyValuePair<int,string>>)progress;
            try
            {
                await Task.Run(()=>job((n,t)=>reporter.Report(new KeyValuePair<int,string>(n,t)),token));
                if(success!=null)success();
            }
            catch(OperationCanceledException){ Note(0,T("Abgebrochen. Bereits geprüfte Archive bleiben erhalten.",
                "Cancelled. Verified archives have been kept.")); }
            catch(Exception e){Error(e);}
            finally {busy=false;body.Enabled=true;abort.Visible=false;cancellation.Dispose();cancellation=null;RefreshPlay();}
        }
        void Install(bool checkOnly)
        {
            ReadForm();
            var s=choices.Paths.Copy();
            if(!checkOnly){
                Util.Check(!Launch.Running(),T("Spiel zum Einrichten zuerst schließen.","Close the game before setup."));
                SaveChoices();
            }
            Work((report,token)=>new Installer(s,report,token).Run(checkOnly,false),null);
        }
        void Play(bool start)
        {
            ReadForm();
            var s=choices.Paths.Copy();
            var mode=(Edition)choices.Mode;
            bool nm=choices.Expansion;
            if(start && (!Discovery.Game(s.Game) || (!Launch.IsClassic(mode) && !Discovery.Port(s.Port)) ||
                (Launch.IsClassic(mode) && !Discovery.Has(s.Game,"Client.exe")) ||
                (nm && !Discovery.Has(s.Game,"BLOOD2NM.REZ")) ||
                (mode==Edition.HD && (Missing(s) || s.Profile=="")))){
                SelectPage(1);
                if(nm && Discovery.Has(s.Game,"BLOOD2NM.REZ"))addon.Checked=true;
                Note(0,T("Ordner prüfen und fehlende HD-Archive erstellen.","Check folders and build any missing HD archives."));return;
            }
            var screen=Screen.FromControl(this).Bounds;
            var psi=Launch.Plan(s,mode,nm,screen.Width,screen.Height);
            if(start)SaveChoices();
            Work((report,token)=>Launch.Check(s,mode,nm,report,token),delegate{
                if(start){
                    if(mode==Edition.HD){Util.SafeFolder(s.Profile);Directory.CreateDirectory(s.Profile);}
                    Launch.Start(psi,Launch.IsClassic(mode));
                    Note(100,T("Spiel gestartet.","Game started.")); WindowState=FormWindowState.Minimized;
                }else Note(100,T("Programm und gewählte Archive geprüft.","Executable and selected archives verified."));
            });
        }
        void Apply()
        {
            ReadForm(); var s=choices.Paths.Copy();
            Util.Check(!Launch.Running(),T("Spiel zuerst beenden.","Close the game first."));
            Launch.ValidateProfile(s);
            Util.Check(graphics.SelectedIndex!=0 || modern.Checked,T("Grafikprofil oder Steuerung wählen.","Select graphics or controls."));
            string confirm=T("Einstellungen in diesem HD-Profil ändern?","Apply settings to this HD profile?")+
                "\n\n"+s.Profile+"\n\n"+(modern.Checked?T("Die Tastenbelegung wird vollständig ersetzt. ","The entire binding map will be replaced. "):"")+
                T("Bisherige Dateien werden unter Backups gesichert.","Existing files will be saved in Backups.");
            if(MessageBox.Show(this,confirm,Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
            int fps=rate.SelectedIndex==6?0:Int32.Parse(rate.SelectedItem.ToString(),Util.Inv);
            string result=Presets.Apply(s,graphics.SelectedIndex,fps,modern.Checked,invert.Checked);
            SaveChoices();Note(100,result);
            graphics.SelectedIndex=0;modern.Checked=false;
        }
        async void QueryUpdate()
        {
            if(updating || busy)return;
            updating=true;
            try
            {
                Note(0,T("Frage GitHub nach der neuesten Version …","Checking the latest GitHub release …"));
                choices.LastChecked=DateTime.UtcNow.Ticks;
                if(updates.Checked)SaveChoices();
                var result=await Task.Run(()=>Updates.Query());
                if(!busy)Note(0,result);
            }
            catch(Exception){if(!busy)Note(0,T("GitHub nicht erreichbar. Offline-Funktionen bleiben verfügbar.",
                "GitHub unavailable. Offline features remain available."));}
            finally{updating=false;}
        }
        void OpenPage(bool release)
        {
            string url=release?Updates.ReleasePage:"https://github.com/nagus1977/openblood2-akven-hd";
            Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing){tips.Dispose();foreach(var f in fonts)f.Dispose();}
            base.Dispose(disposing);
        }
    }
}
