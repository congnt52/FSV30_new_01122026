using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    public class FSV30
    {
        public Form5GAT mainForm;
        public string Name = "FSV30";
        public FSV30(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        Ivi.Visa.Interop.ResourceManager rm = new Ivi.Visa.Interop.ResourceManager();
        Ivi.Visa.Interop.FormattedIO488 fsv = new Ivi.Visa.Interop.FormattedIO488();
        //Form5GAT MainForm = new Form5GAT();

        /// <summary>
        /// Log Adapter
        /// </summary>
        LogAdapter log = LogAdapter.Instance;
        public void Log(string text, LogLevel logLevel = LogLevel.INFO)
        {
            log.Log(text, logLevel, Name, "FSV30");
        }
        public void DashedLineLog(string title = "")
        {
            log.Log(title, LogLevel.DASH);
        }

        public void Connection(string IP, string Cmd, string Instrument, out string manufacturer, out string model, out string serial)
        {
            manufacturer = "ERROR";
            model = "ERROR";
            serial = "ERROR";
            try
            {
                //Disconnect();
                fsv.IO = (Ivi.Visa.Interop.IMessage)rm.Open("TCPIP::" + IP + "::INSTR", Ivi.Visa.Interop.AccessMode.NO_LOCK, 5, " ");
                fsv.IO.Timeout = 3000;
                fsv.WriteString(Cmd, true);
                object[] tmp;
                tmp = (object[])fsv.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                manufacturer = tmp[0].ToString();
                model = tmp[1].ToString();
                serial = tmp[2].ToString();
                if (tmp[1].ToString() == Instrument)
                {
                    Log("FSV30: connected to " + IP, LogLevel.SUCCESS);
                }
                else
                {
                    Log("ERROR: FSV30 connection fail", LogLevel.ERROR);
                }
            }
            catch (Exception ex)
            {
                Log("ERROR: FSV30 connection fail: " + ex.Message, LogLevel.ERROR);
            }
        }

        public void Disconnect()
        {
            if (fsv != null)
            {
                fsv.IO.Close();
            }
        }

        public void SendCmd(string Cmd, out string respond)
        {
            respond = null;
            try
            {
                fsv.WriteString(Cmd, true);
                object[] tmp;
                tmp = (object[])fsv.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                for (int i = 0; i < tmp.GetLength(0); i++)
                {
                    respond += tmp[i].ToString();
                }
            }
            catch
            {
                Log("fsv30 connect: fail", LogLevel.ERROR);
            }
        }

        public void RLEV(string reflever_dBm)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                fsv.WriteString("DISP:TRAC:Y:RLEV " + reflever_dBm + " dBm", true);
                Log("FSV30: ref lever: " + reflever_dBm);
            }
            catch
            {
                Log("ERROR: FSV30 ref lever fail", LogLevel.ERROR);
            }
        }
        public void RLEVOFFS(string refLeverOffSetDB)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                fsv.WriteString("DISP:TRAC:Y:RLEV:OFFS " + refLeverOffSetDB + " dB", true);
                Log("FSV30: reference lever Offset: " + refLeverOffSetDB);
            }
            catch
            {
                Log("ERROR: FSV30 ref lever Offset fail", LogLevel.ERROR);
            }
        }

        public void Swetime(string time)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                fsv.WriteString("SENS:SWE:TIME " + time + "ms", true);
                Log("FSV30: sweep time " + time + "ms");
            }
            catch
            {
                Log("ERROR: FSV30 ref lever Offset fail", LogLevel.ERROR);
            }
        }

        public void LoadNRTMSetup(string NRTMxx)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                fsv.WriteString("INST:DEL '5G NR'");
                fsv.WriteString("MMEM:LOAD:STAT 1,'C:/R_S/Instr/user/NR5G/NRTM/7D1S2U/" + NRTMxx + "_7D1S2U'", true);
                Log("FSV30 load NRTM measurement: " + NRTMxx);
            }
            catch
            {
                Log("FSV30 Load NRTM measurement: FAIL", LogLevel.ERROR);
            }
        }

        public void LoadNRTMSetup(string NRTMxx, string Bw)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                //fsv.WriteString("INST:DEL '5G NR'");
                // fsv.WriteString($"MMEM:LOAD:STAT 1,'C:/R_S/Instr/user/NR5G/NRTM/{Bw}/7D1S2U/" + NRTMxx + "_7D1S2U'", true);
                fsv.WriteString("MMEM:LOAD:STAT 1,'C:\\R_S\\Instr\\user\\NR5G\\Viettel_N40_50MHz\\ACLR_5G_50MHz_test.dfl'", true);
                Log("FSV30 load NRTM measurement: " + NRTMxx);
            }
            catch
            {
                Log("FSV30 Load NRTM measurement: FAIL", LogLevel.ERROR);
            }
        }

        public void LoadSEMSetup(string BW, string TDDFDD)
        {
            fsv.WriteString("INST:DEL '5G NR'");
            fsv.WriteString("MMEM:LOAD:STAT 1,'C:/R_S/Instr/user/NR5G/SEM/SEM_" + BW + "MHz_" + TDDFDD + "'", true);
            Log("FSV30 load SEM measurement: SEM_" + BW + "_" + TDDFDD);
        }
        public void FreqCent(string freq)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                fsv.WriteString("FREQ:CENT " + freq + "Hz", true);
                Log("FSV30: select center frequency: " + freq);

            }
            catch
            {
                Log("ERROR: FSV30 select center frequency fail", LogLevel.ERROR);
            }
        }
        public void CreateDirectoryOnFSV(string directoryPath)
        {
            try
            {
                string currentPath = "";

                // Chuẩn hóa đường dẫn
                string[] folders = directoryPath.Split(
                    new[] { '\\' },
                    StringSplitOptions.RemoveEmptyEntries);

                foreach (string folder in folders)
                {
                    currentPath += (currentPath == "" ? "" : "\\") + folder;

                    // Bỏ qua phần ổ đĩa C:
                    if (currentPath.EndsWith(":"))
                        continue;

                    fsv.WriteString($"MMEM:MDIR '{currentPath}'");
                }

                Log("Create directory on FSV: " + directoryPath);
            }
            catch (Exception ex)
            {
                Log("[Error] Create directory on FSV: " + ex.Message,
                    LogLevel.ERROR);
            }
        }
        public void MakeDir(string dir)
        {
            try
            {
                fsv.WriteString($"MMEM:MDIR '{dir}'");
                System.Threading.Thread.Sleep(5000);
            }
            catch (Exception ex)
            {
                Log("[Error]: " + ex.Message, LogLevel.ERROR);
            }
        }

        public void AutoScale()
        {
            try
            {
                fsv.WriteString(":SENS:ADJ:LEV;*WAI", true); // auto scale window
                System.Threading.Thread.Sleep(5000);
            }
            catch
            {

            }
        }
        public void TakeScreenshot(string filePathVSA)
        {
            try
            {
                fsv.WriteString("HCOP:DEV:LANG PNG");
                fsv.WriteString("HCOP:DEST 'MMEM'");
                fsv.WriteString($"MMEM:NAME \"{filePathVSA}\"");
                fsv.WriteString("HCOP:IMM");

                Log($"FSV-30 Screenshot saved to: {filePathVSA}");
            }
            catch (Exception ex)
            {
                Log("[Error]Save Screen Shot: " + ex.Message, LogLevel.ERROR);
            }
        }

        public void SingleSweepOnOff(int onOff)
        {
            try
            {
                if (onOff == 0)
                {
                    fsv.WriteString("INIT:CONT OFF");
                    System.Threading.Thread.Sleep(5000); //time for VSA change to Ready
                    Log("FSV30: Changed to Single Sweep");
                }
                else if (onOff == 1)
                {
                    fsv.WriteString($"INIT:CONT ON");
                    //System.Threading.Thread.Sleep(2000); //time for VSA change to Ready
                    Log("FSW30: Changed to Continous Sweep");
                }
                else
                {
                    Log("Error: Init SingleSweep/ContinousSweep parameter invalid", LogLevel.ERROR);
                }
            }
            catch (Exception ex)
            {
                Log("[Error] Single Sweep: " + ex.Message, LogLevel.ERROR);
            }
        }

        public void LoadACLRSetup(string BW, string TDDFDD)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1000);
                //fsv.WriteString("INST:DEL '5G NR'");
                //fsv.WriteString("SYST:PRES");
                //Log("LOG: VSA xoa cua so hien tai!");
                //System.Threading.Thread.Sleep(2000);
                fsv.WriteString("MMEM:LOAD:STAT 1,'C:\\R_S\\Instr\\user\\NR5G\\Viettel_N40_50MHz\\ACLR_5G_50MHz_test.dfl'", true);
                //fsv.WriteString("MMEM:LOAD:STAT 1,'C:/R_S/Instr/user/NR5G/ACLR/ACLR_100MHz_TDD'", true);
                System.Threading.Thread.Sleep(5000);
                //Log("LOG: Tai cai dat do ACLR tren VSA!");
                Log("FSV30: Recall state: ACLR_" + BW + "_" + TDDFDD);
            }
            catch
            {
                Log("ERROR: FSV30 recall state ACLR fail", LogLevel.ERROR);
            }
        }

        public void ACLRPower(int port, string TM, out string powMeas,out string power, out string aclrAdjLower, out string aclrAdjUpper, out string aclrAlt1Lower, out string aclrAlt1Upper)
        {
            string[] data = new string[] { "TXPOWER", "LOWER ABS ADJ", "UPPER ABS ADJ", "LOWER ADJ", "UPPER ADJ", "LOWER ABS ALT", "UPPER ABS ALT", "LOWER ALT", "UPPER ALT", "ACLR", "Worst Abs Power" };
            power = "ERROR";
            aclrAdjLower = "ERROR";
            aclrAdjUpper = "ERROR";
            aclrAlt1Lower = "ERROR";
            aclrAlt1Upper = "ERROR";
            powMeas = "ERROR";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                //    TakePhoto(mode); // luu anh

                //   System.Threading.Thread.Sleep(500);
                //fsv.WriteString("CALC:MARK:FUNC:POW:RES:DET? ACP", true);
                fsv.WriteString("CALC:MARK:FUNC:POW:RES? ACP", true);
                object[] fsv30_aclr;
                fsv30_aclr = (object[])fsv.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");

                power = fsv30_aclr[0].ToString();
                aclrAdjLower = fsv30_aclr[1].ToString();
                aclrAdjUpper = fsv30_aclr[2].ToString();
                aclrAlt1Lower = fsv30_aclr[3].ToString();
                aclrAlt1Upper = fsv30_aclr[4].ToString();

                double adjLower = double.Parse(aclrAdjLower, System.Globalization.CultureInfo.InvariantCulture);

                double adjUpper = double.Parse(aclrAdjUpper, System.Globalization.CultureInfo.InvariantCulture);

                double altLower = double.Parse(aclrAlt1Lower,System.Globalization.CultureInfo.InvariantCulture);

                double altUpper = double.Parse(aclrAlt1Upper,System.Globalization.CultureInfo.InvariantCulture);

                double worstAdj = Math.Max(adjLower, adjUpper);

                double worstAlt = Math.Max(altLower, altUpper);

                double worstAclr = Math.Max(worstAdj, worstAlt);

                Log(
            "========== FSV30 ACLR RESULT ==========\n" +
            "TX Power   : " + power + " dBm\n" +
            "ADJ Lower  : " + aclrAdjLower + " dB\n" +
            "ADJ Upper  : " + aclrAdjUpper + " dB\n" +
            "ALT1 Lower : " + aclrAlt1Lower + " dB\n" +
            "ALT1 Upper : " + aclrAlt1Upper + " dB\n" +
            "Worst ADJ  : " + worstAdj.ToString("F2") + " dB\n" +
            "Worst ALT1 : " + worstAlt.ToString("F2") + " dB\n" +
            "Worst ACLR : " + worstAclr.ToString("F2") + " dB\n" +
            "========================================"
        );
                //string[] result = new string[] { Math.Max(tmp1, tmp2).ToString(), Math.Max(tmp3, tmp4).ToString() };
                string[] result =
        {
            worstAclr.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };
                string[] power_result =
        {
            power.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };
                mainForm.DLCsvRecord(data, fsv30_aclr, power_result, "ACLR", TM, fsv30_aclr.Length, result.Length, port);
            }
            catch (Exception ex)
            {
                Log(
                    "FSV30 ACLR Measurement: FAIL - " + ex.Message,
                    LogLevel.ERROR);
            }
        }

    }
}
