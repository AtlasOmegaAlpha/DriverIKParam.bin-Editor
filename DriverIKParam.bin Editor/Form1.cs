using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using System.Xml;

namespace DriverIKParam.bin_Editor
{
    public partial class Form1 : Form
    {
        private static string version = FileVersionInfo.GetVersionInfo(Assembly.GetExecutingAssembly().Location).FileVersion;
        private static string assemblyVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
        private static string eula = "Copyright © 2026 AVS (Atlas Vryzas Software)\n\nPermission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the \"Software\"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:\n\nThe above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.\n\nTHE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.";
        private DriverIKParamHeaderInfo driverIKParamHeader = new DriverIKParamHeaderInfo();
        private DriverIKParamEntryInfo driverIKParamEntry = new DriverIKParamEntryInfo();
        private List<List<List<byte>>> driverIKParamValues;
        private string filePath;

        private enum ExportType
        {
            WholeFile,
            VehicleEntry,
            CharacterEntry
        }

        public Form1()
        {
            InitializeComponent();
            this.Text = "DriverIKParam.bin Editor v" + version;
        }

        public class DriverIKParamHeaderInfo
        {
            [Category("File Information"), DisplayName("\u200B\u200B\u200BValues per entry")]
            [RefreshProperties(RefreshProperties.All)]
            [ReadOnly(true)]
            public int driverIKParamNrValues { get; set; }

            [Category("File Information"), DisplayName("\u200B\u200BNumber of vehicles")]
            [RefreshProperties(RefreshProperties.All)]
            [ReadOnly(true)]
            public int driverIKParamNrVehicles { get; set; }

            [Category("File Information"), DisplayName("\u200BNumber of characters")]
            [RefreshProperties(RefreshProperties.All)]
            [ReadOnly(true)]
            public int driverIKParamNrCharacters { get; set; }

            [Category("Parameters"), DisplayName("Maximum values")]
            [RefreshProperties(RefreshProperties.All)]
            [ReadOnly(false)]
            public float[] driverIKParamMaximumValues { get; set; }

            [Category("Parameters"), DisplayName("Minimum values")]
            [RefreshProperties(RefreshProperties.All)]
            [ReadOnly(false)]
            public float[] driverIKParamMinimumValues { get; set; }
        }

        public class DriverIKParamEntryInfo
        {
            [Category("Entry Information"), DisplayName("\u200BOverride IKParam.ikp")]
            [RefreshProperties(RefreshProperties.All)]
            [ReadOnly(false)]
            public bool driverIKParamOverrideIKP { get; set; }

            [Category("Entry Information"), DisplayName("Weights")]
            [RefreshProperties(RefreshProperties.All)]
            [ReadOnly(false)]
            public byte[] weights { get; set; }
        }

        private string[] vehicles = new string[]
        {
            "Standard Kart S",
            "Standard Kart M",
            "Standard Kart L",
            "Booster Seat",
            "Classic Dragster",
            "Offroader",
            "Mini Beast",
            "Wild Wing",
            "Flame Flyer",
            "Cheep Charger",
            "Super Blooper",
            "Piranha Prowler",
            "Tiny Titan",
            "Daytripper",
            "Jetsetter",
            "Blue Falcon",
            "Sprinter",
            "Honeycoupe",
            "Standard Bike S",
            "Standard Bike M",
            "Standard Bike L",
            "Bullet Bike",
            "Mach Bike",
            "Flame Runner",
            "Bit Bike",
            "Sugarscoot",
            "Wario Bike",
            "Quacker",
            "Zip Zip",
            "Shooting Star",
            "Magikruiser",
            "Sneakster",
            "Spear",
            "Jet Bubble",
            "Dolphin Dasher",
            "Phantom"
        };

        private string[] characters = new string[]
        {
            "Mario",
            "Baby Peach",
            "Waluigi",
            "Bowser",
            "Baby Daisy",
            "Dry Bones",
            "Baby Mario",
            "Luigi",
            "Toad",
            "Donkey Kong",
            "Yoshi",
            "Wario",
            "Baby Luigi",
            "Toadette",
            "Koopa Troopa",
            "Daisy",
            "Peach",
            "Birdo",
            "Diddy Kong",
            "King Boo",
            "Bowser Jr.",
            "Dry Bowser",
            "Funky Kong",
            "Rosalina",
            "Small Mii Outift A (Male)",
            "Small Mii Outfit A (Female)",
            "Small Mii Outfit B (Male)",
            "Small Mii Outfit B (Female)",
            "Small Mii Outfit C (Male)",
            "Small Mii Outfit C (Female)",
            "Medium Mii Outfit A (Male)",
            "Medium Mii Outfit A (Female)",
            "Medium Mii Outfit B (Male)",
            "Medium Mii Outfit B (Female)",
            "Medium Mii Outfit C (Male)",
            "Medium Mii Outfit C (Female)",
            "Large Mii Outfit A (Male)",
            "Large Mii Outfit A (Female)",
            "Large Mii Outfit B (Male)",
            "Large Mii Outfit B (Female)",
            "Large Mii Outfit C (Male)",
            "Large Mii Outfit C (Female)"
        };

        private void openToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "DriverIKParam.bin files (*.bin)|*.bin"
            };

            if (ofd.ShowDialog() == DialogResult.OK)
                OpenFile(ofd.FileName);
        }

        public void OpenFile(string fileName)
        {
            this.treeView1.Nodes[0].ContextMenuStrip = null;
            this.treeView1.Nodes[0].Nodes.Clear();
            this.propertyGrid1.SelectedObject = null;
            this.saveToolStripMenuItem.Enabled = false;
            this.saveAsToolStripMenuItem.Enabled = false;

            EndianReader reader = new EndianReader(new MemoryStream(File.ReadAllBytes(fileName)), Endianness.BigEndian);
            int nrValues = reader.ReadInt32();
            if (nrValues != 0x21)
                throw new Exception("Invalid file: NrValues = " + nrValues.ToString());

            this.driverIKParamHeader.driverIKParamNrValues = nrValues;
            int nrVehicles = reader.ReadInt32();
            if (nrVehicles < 1)
                throw new Exception("Invalid file: NrVehicles = " + nrVehicles.ToString());

            this.driverIKParamHeader.driverIKParamNrVehicles = nrVehicles;
            int nrCharacters = reader.ReadInt32();
            if (nrCharacters < 1)
                throw new Exception("Invalid file: NrCharacters = " + nrCharacters.ToString());

            this.driverIKParamHeader.driverIKParamNrCharacters = nrCharacters;
            int totalFileSize = nrValues * nrCharacters * nrVehicles + 0x10C;
            if (reader.StreamLength != totalFileSize)
                throw new Exception("Invalid file: total file size must be " + totalFileSize + " bytes");

            this.driverIKParamHeader.driverIKParamMaximumValues = reader.ReadFloats(32);
            this.driverIKParamHeader.driverIKParamMinimumValues = reader.ReadFloats(32);
            this.driverIKParamValues = new List<List<List<byte>>>();

            for (int i = 0; i < this.driverIKParamHeader.driverIKParamNrVehicles; i++)
            {
                if (i < this.vehicles.Length)
                    this.treeView1.Nodes[0].Nodes.Add(this.vehicles[i]);
                else
                    this.treeView1.Nodes[0].Nodes.Add("Vehicle " + (i + 1).ToString());

                List<List<byte>> valuesPerVehicle = new List<List<byte>>();
                for (int j = 0; j < this.driverIKParamHeader.driverIKParamNrCharacters; j++)
                {
                    if (j < this.characters.Length)
                        this.treeView1.Nodes[0].Nodes[i].Nodes.Add(this.characters[j]);
                    else
                        this.treeView1.Nodes[0].Nodes[i].Nodes.Add("Character " + (j + 1).ToString());

                    List<byte> valuesPerCharacter = new List<byte>();
                    for (int k = 0; k < this.driverIKParamHeader.driverIKParamNrValues; k++)
                    {
                        valuesPerCharacter.Add(reader.ReadByte());
                    }

                    valuesPerVehicle.Add(valuesPerCharacter);
                    this.treeView1.Nodes[0].Nodes[i].Nodes[j].ContextMenuStrip = this.characterContextMenuStrip;
                }

                this.driverIKParamValues.Add(valuesPerVehicle);
                this.treeView1.Nodes[0].Nodes[i].ContextMenuStrip = this.vehicleContextMenuStrip;
            }

            reader.Close();
            this.treeView1.Nodes[0].ContextMenuStrip = this.wholeFileContextMenuStrip;
            this.propertyGrid1.SelectedObject = this.driverIKParamHeader;
            this.propertyGrid1.ExpandAllGridItems();
            this.saveToolStripMenuItem.Enabled = true;
            this.saveAsToolStripMenuItem.Enabled = true;
            this.treeView1.Nodes[0].Expand();
            this.filePath = fileName;
            this.vehicleRemoveToolStripMenuItem.Enabled = this.driverIKParamHeader.driverIKParamNrVehicles > 1;
            this.characterRemoveToolStripMenuItem.Enabled = this.driverIKParamHeader.driverIKParamNrCharacters > 1;
        }

        private void treeView1_AfterSelect(object sender, TreeViewEventArgs e)
        {
            RefreshPropertyGrid(e.Node);
        }

        private void RefreshPropertyGrid(TreeNode node)
        {
            if (node.Parent == null || node.Parent == this.treeView1.Nodes[0])
            {
                this.propertyGrid1.SelectedObject = this.driverIKParamHeader;
                this.propertyGrid1.ExpandAllGridItems();
                return;
            }

            this.propertyGrid1.SelectedObject = this.driverIKParamEntry;
            this.driverIKParamEntry.driverIKParamOverrideIKP = this.driverIKParamValues[this.treeView1.SelectedNode.Parent.Index][this.treeView1.SelectedNode.Index][0] != 0;
            byte[] arr = new byte[32];
            for (int idx = 0; idx < 32; idx++)
            {
                arr[idx] = this.driverIKParamValues[this.treeView1.SelectedNode.Parent.Index][this.treeView1.SelectedNode.Index][1 + idx];
            }

            this.driverIKParamEntry.weights = arr;
        }

        private void propertyGrid1_PropertyValueChanged(object s, PropertyValueChangedEventArgs e)
        {
            if (this.treeView1.SelectedNode.Parent == null || this.treeView1.SelectedNode.Parent.Text == "DriverIKParam.bin")
                return;

            this.driverIKParamValues[this.treeView1.SelectedNode.Parent.Index][this.treeView1.SelectedNode.Index][0] = this.driverIKParamEntry.driverIKParamOverrideIKP ? (byte)1 : (byte)0;
            byte[] bytes = this.driverIKParamEntry.weights;
            for (int idx = 0; idx < 32 && idx < bytes.Length; idx++)
            {
                this.driverIKParamValues[this.treeView1.SelectedNode.Parent.Index][this.treeView1.SelectedNode.Index][1 + idx] = bytes[idx];
            }
        }

        private void saveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SaveFile(this.filePath);
        }

        private void saveAsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "DriverIKParam.bin files (*.bin)|*.bin"
            };

            if (sfd.ShowDialog() != DialogResult.OK)
                return;

            SaveFile(sfd.FileName);
            this.filePath = sfd.FileName;
        }

        private void SaveFile(string fileName)
        {
            EndianWriter writer = new EndianWriter(File.Open(fileName, FileMode.Create), Endianness.BigEndian);
            this.treeView1.SelectedNode = this.treeView1.Nodes[0];
            writer.WriteInt32(this.driverIKParamHeader.driverIKParamNrValues);
            writer.WriteInt32(this.driverIKParamHeader.driverIKParamNrVehicles);
            writer.WriteInt32(this.driverIKParamHeader.driverIKParamNrCharacters);
            writer.WriteFloats(this.driverIKParamHeader.driverIKParamMaximumValues);
            writer.WriteFloats(this.driverIKParamHeader.driverIKParamMinimumValues);

            for (int i = 0; i < this.driverIKParamHeader.driverIKParamNrVehicles; i++)
            {
                for (int j = 0; j < this.driverIKParamHeader.driverIKParamNrCharacters; j++)
                {
                    for (int k = 0; k < this.driverIKParamHeader.driverIKParamNrValues; k++)
                    {
                        writer.WriteByte(this.driverIKParamValues[i][j][k]);
                    }
                }
            }

            writer.Close();
        }

        private void Form1_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }

        private void Form1_DragDrop(object sender, DragEventArgs e)
        {
            string[] fileList = (string[])e.Data.GetData(DataFormats.FileDrop, false);
            if (fileList != null)
                OpenFile(fileList[0]);
        }

        private void treeView1_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
                this.treeView1.SelectedNode = e.Node;
        }

        private List<ToolStripMenuItem> GetContextMenuItems(ToolStripItemCollection items)
        {
            List<ToolStripMenuItem> result = new List<ToolStripMenuItem>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] is ToolStripMenuItem)
                {
                    ToolStripMenuItem item = (ToolStripMenuItem)items[i];
                    result.Add(item);
                    if (item.HasDropDownItems)
                        result.AddRange(GetContextMenuItems(item.DropDownItems));
                }
            }

            return result;
        }

        private void treeView1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up || e.KeyCode == Keys.Right || e.KeyCode == Keys.Left)
                return;

            Keys pressed = e.KeyCode;
            if (e.Control)
                pressed = pressed | Keys.Control;
            if (e.Shift)
                pressed = pressed | Keys.Shift;
            if (e.Alt)
                pressed = pressed | Keys.Alt;

            ToolStripMenuItem actionItem = new ToolStripMenuItem();
            if (this.treeView1.SelectedNode.Parent == null)
                actionItem = GetContextMenuItems(this.wholeFileContextMenuStrip.Items).FirstOrDefault(x => x.ShortcutKeys == pressed);
            else if (this.treeView1.SelectedNode.Parent.Text == "DriverIKParam.bin")
                actionItem = GetContextMenuItems(this.vehicleContextMenuStrip.Items).FirstOrDefault(x => x.ShortcutKeys == pressed);
            else
                actionItem = GetContextMenuItems(this.characterContextMenuStrip.Items).FirstOrDefault(x => x.ShortcutKeys == pressed);

            if (actionItem != null)
                actionItem.PerformClick();

            e.SuppressKeyPress = true;
        }

        XmlWriterSettings xmlWriterSettings = new XmlWriterSettings()
        {
            Indent = true,
        };

        private void WriteXmlDriverIKParam(XmlWriter writer)
        {
            writer.WriteStartElement("DriverIKParam");
            writer.WriteStartElement("Parameters");
            for (int i = 0; i < this.driverIKParamHeader.driverIKParamMaximumValues.Length; i++)
            {
                writer.WriteStartElement("Maximum_0x" + i.ToString("X2"));
                writer.WriteValue(this.driverIKParamHeader.driverIKParamMaximumValues[i]);
                writer.WriteEndElement();
            }

            for (int i = 0; i < this.driverIKParamHeader.driverIKParamMinimumValues.Length; i++)
            {
                writer.WriteStartElement("Minimum_0x" + i.ToString("X2"));
                writer.WriteValue(this.driverIKParamHeader.driverIKParamMinimumValues[i]);
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
            for (int i = 0; i < this.treeView1.Nodes[0].Nodes.Count; i++)
            {
                WriteXmlDriverIKParamVehicle(writer, i);
            }

            writer.WriteEndElement();
        }

        private void WriteXmlDriverIKParamVehicle(XmlWriter writer, int i)
        {
            writer.WriteStartElement("VehicleEntry");
            writer.WriteAttributeString("name", this.treeView1.Nodes[0].Nodes[i].Text);
            for (int j = 0; j < this.treeView1.Nodes[0].Nodes[i].Nodes.Count; j++)
            {
                WriteXmlDriverIKParamCharacter(writer, i, j);
            }

            writer.WriteEndElement();
        }

        private void WriteXmlDriverIKParamCharacter(XmlWriter writer, int i, int j)
        {
            writer.WriteStartElement("CharacterEntry");
            writer.WriteAttributeString("name", this.treeView1.Nodes[0].Nodes[i].Nodes[j].Text);
            writer.WriteStartElement("OverrideIKP"); // Previously "Enabled"
            writer.WriteValue(this.driverIKParamValues[i][j][0] == 1);
            writer.WriteEndElement();

            for (int b = 1; b <= 32; b++)
            {
                writer.WriteStartElement("Weight_0x" + b.ToString("X2"));
                writer.WriteValue(this.driverIKParamValues[i][j][b]);
                writer.WriteEndElement();
            }
            writer.WriteEndElement();
        }

        private void ExportIkpDialog(ExportType type, bool usingBase)
        {
            float[] ikpFloats = usingBase ? OpenAndReadBaseIKP() : GetDefaultIKPFloats();
            if (ikpFloats.Length < 45)
                return;

            switch (type)
            {
                case ExportType.WholeFile:
                case ExportType.VehicleEntry:
                    {
                        FolderBrowserDialog fbd = new FolderBrowserDialog
                        {
                            Description = "Select the folder where you want to extract all the files.\nWARNING: existing files will be overwritten."
                        };

                        if (fbd.ShowDialog() != DialogResult.OK)
                            return;

                        if (type == ExportType.WholeFile)
                        {
                            for (int i = 0; i < this.treeView1.Nodes[0].Nodes.Count; i++)
                            {
                                for (int j = 0; j < this.treeView1.Nodes[0].Nodes[i].Nodes.Count; j++)
                                {
                                    WriteIKP(Path.Combine(fbd.SelectedPath, this.treeView1.Nodes[0].Nodes[i].Text + "+" + this.treeView1.Nodes[0].Nodes[i].Nodes[j].Text + ".ikp"), i, j, ikpFloats);
                                }
                            }

                            return;
                        }

                        for (int i = 0; i < this.treeView1.SelectedNode.Nodes.Count; i++)
                        {
                            WriteIKP(Path.Combine(fbd.SelectedPath, this.treeView1.SelectedNode.Text + "+" + this.treeView1.SelectedNode.Nodes[i].Text + ".ikp"), this.treeView1.SelectedNode.Index, i, ikpFloats);
                        }
                    }
                    break;

                case ExportType.CharacterEntry:
                    {
                        SaveFileDialog sfd = new SaveFileDialog
                        {
                            Filter = "IKP files (*.ikp)|*.ikp",
                            FileName = "IKParam.ikp"
                        };

                        if (sfd.ShowDialog() != DialogResult.OK)
                            return;

                        WriteIKP(sfd.FileName, this.treeView1.SelectedNode.Parent.Index, this.treeView1.SelectedNode.Index, ikpFloats);
                    }
                    break;
            }
        }

        private float[] OpenAndReadBaseIKP()
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "IKP files (*.ikp)|*.ikp",
                Title = "Select the base IKP file"
            };

            if (ofd.ShowDialog() != DialogResult.OK)
                return new float[] { };

            return ReadIKP(ofd.FileName);
        }

        private float[] ReadIKP(string fileName)
        {
            EndianReader reader = new EndianReader(new MemoryStream(File.ReadAllBytes(fileName)), Endianness.BigEndian);
            if (reader.StreamLength < 0xB4)
                throw new Exception("The selected IKP file must be at least 0xB4 bytes long.");

            float[] ikpFloats = reader.ReadFloats((int)reader.StreamLength / 4);
            reader.Close();
            return ikpFloats;
        }

        private float[] GetDefaultIKPFloats()
        {
            float[] defaultFloats = new float[]
            {
                1.05f, 1.05f, 0.5f, 0.35f,
                0.8f, 0.5f, 0.25f, 0.25f,
                0.4f, 0.3f, 0.3f, 0.4f,
                0.2f, 0.2f, 0.2f, 0.2f,
                0.2f, 0.02f, 0.5f, 1.2f,
                0.8f, 0.9f, -1f, 1f,
                0f, 45f, 10f, 105f,
                0.5f, 0.85f, 0.25f, 0.13f,
                0.6f, 0.8f, 0.3f, 0.4f,
                80f, 1f, 1f, 1f,
                1f, 1f, 1f, 1f,
                1f, 0f, 0f, 0f,
                0f, 0f, 0f, 0f,
                0f, 0f, 0f, 0f,
                0f, 0f, 0f, 0f,
                0f, 0f, 0f, 0f,
                0f, 0f, 0f, 0f
            };

            return defaultFloats;
        }

        private void WriteIKP(string fileName, int i, int j, float[] ikpFloats)
        {
            EndianWriter writer = new EndianWriter(File.Open(fileName, FileMode.Create), Endianness.BigEndian);
            writer.WriteFloats(ikpFloats);
            writer.Position = 0x18;
            writer.WriteFloat(GetFloatFromWeight(i, j, 6));
            writer.WriteFloat(GetFloatFromWeight(i, j, 7));
            writer.WriteFloat(GetFloatFromWeight(i, j, 8));
            writer.WriteFloat(GetFloatFromWeight(i, j, 3));
            writer.WriteFloat(GetFloatFromWeight(i, j, 4));
            writer.WriteFloat(GetFloatFromWeight(i, j, 5));
            writer.WriteFloat(GetFloatFromWeight(i, j, 0));
            writer.WriteFloat(GetFloatFromWeight(i, j, 1));
            writer.WriteFloat(GetFloatFromWeight(i, j, 2));
            writer.WriteFloat(GetFloatFromWeight(i, j, 9));
            writer.Position = 0x48;
            writer.WriteFloat(GetFloatFromWeight(i, j, 10));
            writer.WriteFloat(GetFloatFromWeight(i, j, 11));
            writer.Position = 0x64;
            writer.WriteFloat(GetFloatFromWeight(i, j, 12));
            writer.WriteFloat(GetFloatFromWeight(i, j, 13));
            writer.WriteFloat(GetFloatFromWeight(i, j, 14));
            writer.WriteFloat(GetFloatFromWeight(i, j, 16));
            writer.WriteFloat(GetFloatFromWeight(i, j, 17));
            writer.WriteFloat(GetFloatFromWeight(i, j, 18));
            writer.WriteFloat(GetFloatFromWeight(i, j, 19));
            writer.WriteFloat(GetFloatFromWeight(i, j, 20));
            writer.WriteFloat(GetFloatFromWeight(i, j, 21));
            writer.WriteFloat(GetFloatFromWeight(i, j, 22));
            writer.WriteFloat(GetFloatFromWeight(i, j, 23));
            writer.WriteFloat(GetFloatFromWeight(i, j, 15));
            writer.WriteFloat(GetFloatFromWeight(i, j, 24));
            writer.WriteFloat(GetFloatFromWeight(i, j, 25));
            writer.WriteFloat(GetFloatFromWeight(i, j, 26));
            writer.WriteFloat(GetFloatFromWeight(i, j, 27));
            writer.WriteFloat(GetFloatFromWeight(i, j, 28));
            writer.WriteFloat(GetFloatFromWeight(i, j, 29));
            writer.WriteFloat(GetFloatFromWeight(i, j, 30));
            writer.WriteFloat(GetFloatFromWeight(i, j, 31));
            writer.Close();
        }

        private float GetFloatFromWeight(int i, int j, int idx)
        {
            byte weight = this.driverIKParamValues[i][j][1 + idx];
            return GetFloatFromWeight(i, j, idx, weight);
        }

        private float GetFloatFromWeight(int i, int j, int idx, byte weight)
        {
            float minimum = this.driverIKParamHeader.driverIKParamMinimumValues[idx];
            float maximum = this.driverIKParamHeader.driverIKParamMaximumValues[idx];
            float rawValue = minimum + (float)(weight / 255f) * (maximum - minimum);
            return (float)Math.Round(rawValue, 2);
        }

        private string GetWeightFromFloat(float[] floats, int floatIdx, int idx)
        {
            float value = floats[floatIdx];
            float minimum = this.driverIKParamHeader.driverIKParamMinimumValues[idx];
            float maximum = this.driverIKParamHeader.driverIKParamMaximumValues[idx];
            int i = this.treeView1.SelectedNode.Parent.Index;
            int j = this.treeView1.SelectedNode.Index;

            if (value < minimum)
            {
                this.driverIKParamValues[i][j][1 + idx] = 0;
                return "Value[" + idx + "] at 0x" + (floatIdx * 4).ToString("X") + " (" + value + ") is below minimum (" + minimum + "); setting to 0";
            }

            if (value > maximum)
            {
                this.driverIKParamValues[i][j][1 + idx] = 255;
                return "Value[" + idx + "] at 0x" + (floatIdx * 4).ToString("X") + " (" + value + ") is above maximum (" + maximum + "); setting to 255";
            }

            if (minimum == maximum) // Prevent division by zero
            {
                this.driverIKParamValues[i][j][1 + idx] = 0;
                return "";
            }

            float normalizedValue = (value - minimum) / (maximum - minimum);
            byte weight = (byte)Math.Round(normalizedValue * 255f, 2);

            this.driverIKParamValues[i][j][1 + idx] = weight;
            return "";
        }

        private void ExportXmlDialog(ExportType type)
        {
            SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "XML files (*.xml)|*.xml"
            };

            switch (type)
            {
                case ExportType.WholeFile:
                    sfd.FileName = "DriverIKParam.xml";
                    break;

                case ExportType.VehicleEntry:
                    sfd.FileName = this.treeView1.SelectedNode.Text + ".xml";
                    break;

                case ExportType.CharacterEntry:
                    sfd.FileName = this.treeView1.SelectedNode.Parent.Text + "+" + this.treeView1.SelectedNode.Text + ".xml";
                    break;
            }

            if (sfd.ShowDialog() != DialogResult.OK)
                return;

            XmlWriter writer = XmlWriter.Create(sfd.FileName, xmlWriterSettings);
            writer.WriteStartDocument();

            switch (type)
            {
                case ExportType.WholeFile:
                    WriteXmlDriverIKParam(writer);
                    break;

                case ExportType.VehicleEntry:
                    WriteXmlDriverIKParamVehicle(writer, this.treeView1.SelectedNode.Index);
                    break;

                case ExportType.CharacterEntry:
                    WriteXmlDriverIKParamCharacter(writer, this.treeView1.SelectedNode.Parent.Index, this.treeView1.SelectedNode.Index);
                    break;
            }

            writer.WriteEndDocument();
            writer.Close();
        }

        private bool CompareStrings(string s1, string s2)
        {
            return string.Equals(s1, s2, StringComparison.OrdinalIgnoreCase);
        }

        private void ReadXmlDriverIKParam(XmlReader reader)
        {
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.EndElement && CompareStrings(reader.Name, "DriverIKParam"))
                    return;

                if (reader.NodeType != XmlNodeType.Element || !CompareStrings(reader.Name, "DriverIKParam"))
                    continue;

                while (reader.Read())
                {
                    if (reader.NodeType != XmlNodeType.Element)
                        continue;

                    if (CompareStrings(reader.Name, "Parameters"))
                    {
                        if ((reader.NodeType == XmlNodeType.EndElement && CompareStrings(reader.Name, "Parameters")) || reader.NodeType != XmlNodeType.Element)
                            continue;

                        for (int i = 0; i < this.driverIKParamHeader.driverIKParamMaximumValues.Length + this.driverIKParamHeader.driverIKParamMinimumValues.Length; i++)
                        {
                            if (CompareStrings(reader.Name, "Params_" + i.ToString("D2"))) // Compatibility
                            {
                                if (i < 32)
                                    this.driverIKParamHeader.driverIKParamMaximumValues[i] = reader.ReadElementContentAsFloat();
                                else
                                    this.driverIKParamHeader.driverIKParamMinimumValues[i - 32] = reader.ReadElementContentAsFloat();
                            }
                            else if (i < 32 && CompareStrings(reader.Name, "Maximum_0x" + i.ToString("X2")))
                                this.driverIKParamHeader.driverIKParamMaximumValues[i] = reader.ReadElementContentAsFloat();
                            else if (i >= 32 && CompareStrings(reader.Name, "Minimum_0x" + (i - 32).ToString("X2")))
                                this.driverIKParamHeader.driverIKParamMinimumValues[i - 32] = reader.ReadElementContentAsFloat();
                        }
                    }

                    for (int i = 0; i < this.treeView1.Nodes[0].Nodes.Count; i++)
                    {
                        ReadXmlDriverIKParamVehicle(reader, i);
                    }
                }
            }
        }

        private void ReadXmlDriverIKParamVehicle(XmlReader reader, int i)
        {
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.EndElement && CompareStrings(reader.Name, "VehicleEntry"))
                    return;

                if (reader.NodeType != XmlNodeType.Element || !CompareStrings(reader.Name, "VehicleEntry"))
                    continue;

                for (int j = 0; j < this.treeView1.Nodes[0].Nodes[i].Nodes.Count; j++)
                {
                    ReadXmlDriverIKParamCharacter(reader, i, j);
                }
            }
        }

        private void ReadXmlDriverIKParamCharacter(XmlReader reader, int i, int j)
        {
            while (reader.Read())
            {
                if (reader.NodeType != XmlNodeType.Element || !CompareStrings(reader.Name, "CharacterEntry"))
                    continue;

                while (reader.Read())
                {
                    if (reader.NodeType == XmlNodeType.EndElement && CompareStrings(reader.Name, "CharacterEntry"))
                        return;

                    if (reader.NodeType != XmlNodeType.Element)
                        continue;

                    string name = reader.Name.ToLower();
                    if (name == "overrideikp" || name == "enabled") // Keeping "Enabled" for compatibility
                    {
                        this.driverIKParamValues[i][j][0] = reader.ReadElementContentAsBoolean() ? (byte)1 : (byte)0;
                        continue;
                    }

                    if (name.StartsWith("weight_0x") || name.StartsWith("unknown_0x")) // Keeping "Unknown_0xX" for compatibility
                    {
                        string hex = reader.Name.Substring(reader.Name.IndexOf("_0x", StringComparison.OrdinalIgnoreCase) + 3);
                        if (int.TryParse(hex, NumberStyles.HexNumber, null, out int val))
                        {
                            if (val >= 1 && val <= 32)
                            {
                                this.driverIKParamValues[i][j][val] = (byte)reader.ReadElementContentAsInt();
                                continue;
                            }
                        }
                    }

                    reader.Skip();
                }
            }
        }

        private void ReplaceXmlDialog(ExportType type)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "XML files (*.xml)|*.xml"
            };

            if (ofd.ShowDialog() != DialogResult.OK)
                return;

            XmlReader reader = XmlReader.Create(ofd.FileName);
            switch (type)
            {
                case ExportType.WholeFile:
                    ReadXmlDriverIKParam(reader);
                    break;

                case ExportType.VehicleEntry:
                    ReadXmlDriverIKParamVehicle(reader, this.treeView1.SelectedNode.Index);
                    break;

                case ExportType.CharacterEntry:
                    ReadXmlDriverIKParamCharacter(reader, this.treeView1.SelectedNode.Parent.Index, this.treeView1.SelectedNode.Index);
                    break;
            }

            reader.Close();
            RefreshPropertyGrid(this.treeView1.SelectedNode);
        }

        private void wholeFileExportAsXmlToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportXmlDialog(ExportType.WholeFile);
        }

        private void vehicleExportAsXmlToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportXmlDialog(ExportType.VehicleEntry);
        }

        private void characterExportAsXmlToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportXmlDialog(ExportType.CharacterEntry);
        }

        private void wholeFileReplaceFromXmlToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ReplaceXmlDialog(ExportType.WholeFile);
        }

        private void vehicleReplaceFromXmlToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ReplaceXmlDialog(ExportType.VehicleEntry);
        }

        private void characterReplaceFromXmlToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ReplaceXmlDialog(ExportType.CharacterEntry);
        }

        private void wholeFileExportAllAsIndividualIkpsWithDefaultsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportIkpDialog(ExportType.WholeFile, false);
        }

        private void wholeFileExportAllAsIndividualIkpsUsingBaseToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportIkpDialog(ExportType.WholeFile, true);
        }

        private void vehicleExportAllAsIndividualIkpsWithDefaultsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportIkpDialog(ExportType.VehicleEntry, false);
        }

        private void vehicleExportAllAsIndividualIkpsUsingBaseToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportIkpDialog(ExportType.VehicleEntry, true);
        }

        private void characterExportAsIkpWithDefaultsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportIkpDialog(ExportType.CharacterEntry, false);
        }

        private void characterExportAsIkpUsingBaseToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportIkpDialog(ExportType.CharacterEntry, true);
        }

        private void characterImportFromIKPToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "IKP files (*.ikp)|*.ikp"
            };

            if (ofd.ShowDialog() != DialogResult.OK)
                return;

            float[] ikpFloats = ReadIKP(ofd.FileName);
            if (ikpFloats.Length < 45)
                return;

            string[] warnings = new string[]
            {
                GetWeightFromFloat(ikpFloats, 6, 6),
                GetWeightFromFloat(ikpFloats, 7, 7),
                GetWeightFromFloat(ikpFloats, 8, 8),
                GetWeightFromFloat(ikpFloats, 9, 3),
                GetWeightFromFloat(ikpFloats, 10, 4),
                GetWeightFromFloat(ikpFloats, 11, 5),
                GetWeightFromFloat(ikpFloats, 12, 0),
                GetWeightFromFloat(ikpFloats, 13, 1),
                GetWeightFromFloat(ikpFloats, 14, 2),
                GetWeightFromFloat(ikpFloats, 15, 9),
                GetWeightFromFloat(ikpFloats, 18, 10),
                GetWeightFromFloat(ikpFloats, 19, 11),
                GetWeightFromFloat(ikpFloats, 25, 12),
                GetWeightFromFloat(ikpFloats, 26, 13),
                GetWeightFromFloat(ikpFloats, 27, 14),
                GetWeightFromFloat(ikpFloats, 28, 16),
                GetWeightFromFloat(ikpFloats, 29, 17),
                GetWeightFromFloat(ikpFloats, 30, 18),
                GetWeightFromFloat(ikpFloats, 31, 19),
                GetWeightFromFloat(ikpFloats, 32, 20),
                GetWeightFromFloat(ikpFloats, 33, 21),
                GetWeightFromFloat(ikpFloats, 34, 22),
                GetWeightFromFloat(ikpFloats, 35, 23),
                GetWeightFromFloat(ikpFloats, 36, 15),
                GetWeightFromFloat(ikpFloats, 37, 24),
                GetWeightFromFloat(ikpFloats, 38, 25),
                GetWeightFromFloat(ikpFloats, 39, 26),
                GetWeightFromFloat(ikpFloats, 40, 27),
                GetWeightFromFloat(ikpFloats, 41, 28),
                GetWeightFromFloat(ikpFloats, 42, 29),
                GetWeightFromFloat(ikpFloats, 43, 30),
                GetWeightFromFloat(ikpFloats, 44, 31)
            };

            int nrValidWarnings = 0;
            StringBuilder sb = new StringBuilder();
            foreach (string warning in warnings)
            {
                if (string.IsNullOrEmpty(warning))
                    continue;

                sb.AppendLine(warning + ";");
                nrValidWarnings++;
            }

            if (nrValidWarnings > 0)
                MessageBox.Show(warnings.Length + " warnings found:" + Environment.NewLine + sb.ToString().TrimEnd(';'), "Warnings when importing", MessageBoxButtons.OK, MessageBoxIcon.Warning);

            RefreshPropertyGrid(this.treeView1.SelectedNode);
        }

        private void wholeFileExportAllAsXmlToolStripMenuItem_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog fbd = new FolderBrowserDialog
            {
                Description = "Select the folder where you want to extract all the files.\nWARNING: existing files will be overwritten."
            };

            if (fbd.ShowDialog() != DialogResult.OK)
                return;

            for (int i = 0; i < this.treeView1.Nodes[0].Nodes.Count; i++)
            {
                for (int j = 0; j < this.treeView1.Nodes[0].Nodes[i].Nodes.Count; j++)
                {
                    XmlWriter writer = XmlWriter.Create(Path.Combine(fbd.SelectedPath, this.treeView1.Nodes[0].Nodes[i].Text + "+" + this.treeView1.Nodes[0].Nodes[i].Nodes[j].Text + ".xml"), this.xmlWriterSettings);
                    writer.WriteStartDocument();
                    WriteXmlDriverIKParamCharacter(writer, i, j);
                    writer.WriteEndDocument();
                    writer.Close();
                }
            }
        }

        private void vehicleExportAllAsXmlToolStripMenuItem_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog fbd = new FolderBrowserDialog
            {
                Description = "Select the folder where you want to extract all the files.\nWARNING: existing files will be overwritten."
            };

            if (fbd.ShowDialog() != DialogResult.OK)
                return;

            for (int i = 0; i < this.treeView1.SelectedNode.Nodes.Count; i++)
            {
                XmlWriter writer = XmlWriter.Create(Path.Combine(fbd.SelectedPath, this.treeView1.SelectedNode.Text + "+" + this.treeView1.SelectedNode.Nodes[i].Text + ".xml"), this.xmlWriterSettings);
                writer.WriteStartDocument();
                WriteXmlDriverIKParamCharacter(writer, this.treeView1.SelectedNode.Index, i);
                writer.WriteEndDocument();
                writer.Close();
            }
        }

        private void wholeFileAddVehicleToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.treeView1.Nodes[0].Nodes.Add("Vehicle " + (this.treeView1.Nodes[0].Nodes.Count + 1).ToString());
            List<List<byte>> newValues = new List<List<byte>>();

            foreach (TreeNode n in this.treeView1.Nodes[0].Nodes[0].Nodes)
            {
                this.treeView1.Nodes[0].LastNode.Nodes.Add(new TreeNode(n.Text));
                this.treeView1.Nodes[0].LastNode.LastNode.ContextMenuStrip = this.characterContextMenuStrip;
                newValues.Add(new byte[33].ToList());
            }

            this.treeView1.Nodes[0].LastNode.ContextMenuStrip = this.vehicleContextMenuStrip;
            this.driverIKParamValues.Add(newValues);
            this.driverIKParamHeader.driverIKParamNrVehicles++;
            this.treeView1.SelectedNode = this.treeView1.Nodes[0].Nodes[0];
            this.treeView1.SelectedNode = this.treeView1.Nodes[0];
            this.vehicleRemoveToolStripMenuItem.Enabled = true;
        }

        private void wholeFileAddCharacterToolStripMenuItem_Click(object sender, EventArgs e)
        {
            for (int i = 0; i < this.treeView1.Nodes[0].Nodes.Count; i++)
            {
                this.treeView1.Nodes[0].Nodes[i].Nodes.Add("Character " + this.treeView1.Nodes[0].Nodes[0].Nodes.Count.ToString());
                this.treeView1.Nodes[0].Nodes[i].LastNode.ContextMenuStrip = this.characterContextMenuStrip;
                this.driverIKParamValues[i].Add(new byte[33].ToList());
            }

            this.driverIKParamHeader.driverIKParamNrCharacters++;
            this.treeView1.SelectedNode = this.treeView1.Nodes[0].Nodes[0];
            this.treeView1.SelectedNode = this.treeView1.Nodes[0];
            this.characterRemoveToolStripMenuItem.Enabled = true;
        }

        private void vehicleRemoveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.driverIKParamValues.Remove(this.driverIKParamValues[this.treeView1.SelectedNode.Index]);
            this.treeView1.SelectedNode.Remove();
            this.driverIKParamHeader.driverIKParamNrVehicles--;

            if (this.driverIKParamHeader.driverIKParamNrVehicles == 1)
                this.vehicleRemoveToolStripMenuItem.Enabled = false;
        }

        private void characterRemoveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            for (int i = 0; i < this.driverIKParamHeader.driverIKParamNrVehicles; i++)
            {
                this.driverIKParamValues[i].Remove(this.driverIKParamValues[i][this.treeView1.SelectedNode.Index]);
                this.treeView1.Nodes[0].Nodes[i].Nodes[this.treeView1.SelectedNode.Index].Remove();
            }

            this.driverIKParamHeader.driverIKParamNrCharacters--;
            if (this.driverIKParamHeader.driverIKParamNrCharacters == 1)
                this.characterRemoveToolStripMenuItem.Enabled = false;
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Environment.Exit(0);
        }

        private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MessageBox.Show("This program was made by Atlas. It allows you to modify Mario Kart Wii's DriverIKParam.bin file.\n\nAssembly version: " + assemblyVersion + "\n\n" + eula, "About DriverIKParam.bin Editor", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void CTWiikiPageToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Process.Start("https://wiki.tockdom.com/wiki/DriverIKParam.bin_Editor");
        }

        private void blankValuesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.driverIKParamValues[this.treeView1.SelectedNode.Parent.Index][this.treeView1.SelectedNode.Index] = new List<byte>(new byte[33]);
            RefreshPropertyGrid(this.treeView1.SelectedNode);
        }
    }
}
