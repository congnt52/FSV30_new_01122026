using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Globalization;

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
        public string SEMTxPower { get; private set; } = "ERROR";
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
        private void CheckSpurError()
        {
            fsv.WriteString("SYST:ERR?", true);

            string response = fsv.ReadString().Trim();

            if (!response.StartsWith("0,") &&
                !response.StartsWith("+0,"))
            {
                throw new Exception(
                    "FSV30 SCPI Error: " + response);
            }
        }


        public void SpurMeas(int port, out double?[] spur)
        {
            spur = new double?[20];

            int oldTimeout = fsv.IO.Timeout;

            try
            {
                if (mainForm.measurementBackgroundWorker
                    .CancellationPending)
                    return;

                // Timeout riêng cho bài Spurious: 5 phút
                fsv.IO.Timeout = 300000;

                Log($"FSV30: Start Spurious Port {port}");

                // Dừng phép đo cũ
                fsv.WriteString("ABOR", true);
                fsv.WriteString("*CLS", true);

                // Single sweep
                fsv.WriteString("INIT:CONT OFF", true);

                // Enable List Evaluation
                fsv.WriteString("CALC:PSE:AUTO ON", true);
                fsv.WriteString("CALC:PSE:SUBR 1", true);

                CheckSpurError();

                // Bắt đầu phép đo
                Log("FSV30: Waiting for Spurious sweep");

                fsv.WriteString("INIT;*OPC?", true);

                string opc = fsv.ReadString().Trim();

                if (opc != "1" && opc != "+1")
                {
                    throw new Exception(
                        "Spurious sweep incomplete: " + opc);
                }

                Log("FSV30: Spurious sweep completed");

                CheckSpurError();

                if (mainForm.measurementBackgroundWorker
                    .CancellationPending)
                    return;

                // Đọc bảng kết quả
                fsv.WriteString("FORM ASC", true);
                fsv.WriteString("TRAC:DATA? SPUR", true);

                string raw = fsv.ReadString().Trim();

                Log("FSV30 SPUR RAW: " + raw);

                CheckSpurError();

                if (string.IsNullOrWhiteSpace(raw))
                {
                    throw new Exception(
                        "Spurious result is empty");
                }

                string[] values = raw.Split(',');

                Log($"FSV30 SPUR DATA COUNT: {values.Length}");

                const int expectedRanges = 5;

                double[] expectedLow =
                {
            9000,
            150000,
            30000000,
            1000000000,
            2440000000
        };

                double[] expectedUp =
                {
            150000,
            30000000,
            1000000000,
            2260000000,
            12750000000
        };

                double[] expectedRbw =
                {
            1000,
            10000,
            100000,
            1000000,
            1000000
        };

                int stride;

                if (values.Length == expectedRanges * 6)
                {
                    stride = 6;
                }
                else if (values.Length == expectedRanges * 11)
                {
                    stride = 11;
                }
                else
                {
                    throw new Exception(
                        "Unexpected Spurious data count: "
                        + values.Length);
                }

                string[] data =
                {
            "RANGE",
            "RANGE LOW (Hz)",
            "RANGE UP (Hz)",
            "RBW (Hz)",
            "FREQUENCY (Hz)",
            "POWER ABS (dBm)",
            "LIMIT (dBm)",
            "DELTA LIMIT (dB)",
            "PASS/FAIL"
        };

                List<object[]> csvRows =
                    new List<object[]>();

                double?[] measured = new double?[20];

                double worstDelta =
                    double.NegativeInfinity;

                for (int i = 0; i < expectedRanges; i++)
                {
                    int index = i * stride;

                    double rangeLow;
                    double rangeUp;
                    double rbw;
                    double frequency;
                    double powerAbs;
                    double deltaLimit;

                    if (stride == 6)
                    {
                        rangeLow =
                            ParseSpurValue(values[index]);

                        rangeUp =
                            ParseSpurValue(values[index + 1]);

                        rbw =
                            ParseSpurValue(values[index + 2]);

                        frequency =
                            ParseSpurValue(values[index + 3]);

                        powerAbs =
                            ParseSpurValue(values[index + 4]);

                        deltaLimit =
                            ParseSpurValue(values[index + 5]);
                    }
                    else
                    {
                        rangeLow =
                            ParseSpurValue(values[index + 1]);

                        rangeUp =
                            ParseSpurValue(values[index + 2]);

                        rbw =
                            ParseSpurValue(values[index + 3]);

                        frequency =
                            ParseSpurValue(values[index + 4]);

                        powerAbs =
                            ParseSpurValue(values[index + 5]);

                        deltaLimit =
                            ParseSpurValue(values[index + 7]);
                    }

                    // Kiểm tra cấu hình từng range
                    if (!SpurNear(rangeLow, expectedLow[i]) ||
                        !SpurNear(rangeUp, expectedUp[i]) ||
                        !SpurNear(rbw, expectedRbw[i]))
                    {
                        throw new Exception(
                            $"Invalid configuration at Range {i + 1}");
                    }

                    if (frequency < rangeLow ||
                        frequency > rangeUp)
                    {
                        throw new Exception(
                            $"Invalid frequency at Range {i + 1}");
                    }

                    // Tính limit thực tế
                    double limit = powerAbs - deltaLimit;

                    // Kiểm tra limit theo DFL hiện tại
                    if (Math.Abs(limit - (-13.0)) > 0.05)
                    {
                        throw new Exception(
                            $"Unexpected limit at Range {i + 1}: "
                            + limit.ToString("F2"));
                    }

                    measured[i] = deltaLimit;

                    worstDelta = Math.Max(
                        worstDelta, deltaLimit);

                    string passFail =
                        deltaLimit > 0 ? "FAIL" : "PASS";

                    object[] row =
                    {
                i + 1,

                rangeLow.ToString(
                    "G17", CultureInfo.InvariantCulture),

                rangeUp.ToString(
                    "G17", CultureInfo.InvariantCulture),

                rbw.ToString(
                    "G17", CultureInfo.InvariantCulture),

                frequency.ToString(
                    "G17", CultureInfo.InvariantCulture),

                powerAbs.ToString(
                    "F2", CultureInfo.InvariantCulture),

                limit.ToString(
                    "F2", CultureInfo.InvariantCulture),

                deltaLimit.ToString(
                    "F2", CultureInfo.InvariantCulture),

                passFail
            };

                    csvRows.Add(row);

                    Log($"Spur Range {i + 1}: " +
                        $"Freq={frequency} Hz, " +
                        $"Power={powerAbs:F2} dBm, " +
                        $"Delta={deltaLimit:F2} dB, " +
                        passFail);
                }

                // Đối chiếu Limit Check của máy đo
                fsv.WriteString("CALC:LIM:FAIL?", true);

                string limitStatus =
                    fsv.ReadString().Trim();

                CheckSpurError();

                bool machineFail;

                if (limitStatus == "0" ||
                    limitStatus == "+0")
                {
                    machineFail = false;
                }
                else if (limitStatus == "1" ||
                         limitStatus == "+1")
                {
                    machineFail = true;
                }
                else
                {
                    throw new Exception(
                        "Invalid Limit Check: " + limitStatus);
                }

                if (machineFail != (worstDelta > 0))
                {
                    throw new Exception(
                        "Spurious Delta and Limit Check mismatch");
                }

                if (mainForm.measurementBackgroundWorker
                    .CancellationPending)
                    return;

                // Xuất CSV đầy đủ 5 range
                foreach (object[] row in csvRows)
                {
                    mainForm.DLCsvRecord(
                        data,
                        row,
                        null,
                        "Spurious_General",
                        "NRTM_11",
                        row.Length,
                        0,
                        port);
                }

                // Trả kết quả về BackgroundWorker
                spur = measured;

                Log($"FSV30 Spurious Port {port}: " +
                    $"Worst Delta = {worstDelta:F2} dB");
            }
            catch (Exception ex)
            {
                spur = new double?[20];

                Log("FSV30 Spurious Measurement FAIL: "
                    + ex.Message, LogLevel.ERROR);

                throw;
            }
            finally
            {
                // Khôi phục timeout ban đầu
                fsv.IO.Timeout = oldTimeout;
            }
        }


        public void LoadSpurSetup(
            string mode, string Freq, string RBW)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker
                    .CancellationPending)
                    return;

                string folder =
                    @"C:\R_S\Instr\user\NR5G\Viettel_N40_50MHz\";

                string filename;

                switch (mode)
                {
                    case "General":
                        filename = "TX-SPUR-GEN-BOT.dfl";
                        break;

                    default:
                        throw new Exception(
                            "Unsupported Spur mode: " + mode);
                }

                string path = folder + filename;

                fsv.WriteString("ABOR", true);
                fsv.WriteString("*CLS", true);

                // Recall file DFL
                fsv.WriteString(
                    $"MMEM:LOAD:STAT 1,'{path}'", true);

                fsv.WriteString("*OPC?", true);

                if (fsv.ReadString().Trim() != "1")
                {
                    throw new Exception(
                        "Recall setup incomplete");
                }

                CheckSpurError();

                // Stop continuous measurement
                fsv.WriteString("ABOR", true);
                fsv.WriteString("INIT:CONT OFF", true);

                // Enable result table
                fsv.WriteString("CALC:PSE:AUTO ON", true);

                // One peak per range
                fsv.WriteString("CALC:PSE:SUBR 1", true);

                CheckSpurError();

                Log("FSV30 Recall Spurious: " + filename);
            }
            catch (Exception ex)
            {
                Log("FSV30 LoadSpurSetup FAIL: " +
                    ex.Message, LogLevel.ERROR);

                throw;
            }
        }


        private double ParseSpurValue(string value)
        {
            double result;

            if (!double.TryParse(
                value.Trim(),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out result))
            {
                throw new Exception(
                    "Invalid Spur value: " + value);
            }

            if (double.IsNaN(result) ||
                double.IsInfinity(result) ||
                Math.Abs(result) >= 1e30)
            {
                throw new Exception(
                    "Invalid Spur measurement: " + value);
            }

            return result;
        }

        private bool SpurNear(double actual, double expected)
        {
            return Math.Abs(actual - expected)
                <= Math.Max(1.0, Math.Abs(expected) * 0.000001);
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

        //public void LoadSEMSetup(string BW, string TDDFDD)
        //{
        //    fsv.WriteString("INST:DEL '5G NR'");
        //    //fsv.WriteString("MMEM:LOAD:STAT 1,'C:/R_S/Instr/user/NR5G/SEM/SEM_" + BW + "MHz_" + TDDFDD + "'", true);
        //    fsv.WriteString("MMEM:LOAD:STAT 1,'C:\\R_S\\Instr\\user\\NR5G\\Viettel_N40_50MHz\\SEM.dfl'", true);
        //    Log("FSV30 load SEM measurement: SEM_" + BW + "_" + TDDFDD);
        //}

        public void LoadSEMSetup(string BW, string TDDFDD)
        {
            if (mainForm.measurementBackgroundWorker.CancellationPending)
                return;

            int oldTimeout = fsv.IO.Timeout;

            try
            {
                if (BW != "50")
                    throw new Exception("SEM setup only supports 50MHz");

                fsv.IO.Timeout = 60000;

                fsv.WriteString("ABOR", true);

                fsv.WriteString(
                    @"MMEM:LOAD:STAT 1,'C:\R_S\Instr\user\NR5G\Viettel_N40_50MHz\SEM.dfl'",
                    true);

                fsv.WriteString("*OPC?", true);

                if (fsv.ReadString().Trim() != "1")
                    throw new Exception("SEM setup loading not completed");

                Log("FSV30: Load SEM.dfl successfully",
                    LogLevel.SUCCESS);
            }
            catch (Exception ex)
            {
                Log("FSV30 Load SEM setup: FAIL! " + ex.Message,
                    LogLevel.ERROR);

                throw;
            }
            finally
            {
                fsv.IO.Timeout = oldTimeout;
            }
        }


        public void SEMMeas(
            int port,
            string TM,
            out double absPwr1,
            out double absPwr2,
            out double absPwr3,
            out double semLimit)
        {
            absPwr1 = double.NaN;
            absPwr2 = double.NaN;
            absPwr3 = double.NaN;
            semLimit = double.NaN;
            SEMTxPower = "ERROR";
            if (mainForm.measurementBackgroundWorker.CancellationPending)
                return;

            int oldTimeout = fsv.IO.Timeout;

            try
            {
                fsv.IO.Timeout = 60000;

                // 1. Chạy một phép đo mới
                fsv.WriteString("ABOR", true);
                fsv.WriteString("INIT:CONT OFF", true);
                fsv.WriteString("INIT;*OPC?", true);

                string opc = fsv.ReadString().Trim();

                if (opc != "1")
                    throw new Exception("SEM sweep not completed");

                // 2. Đọc kết quả SEM
                fsv.WriteString("TRAC:DATA? LIST", true);

                object[] semData = (object[])fsv.ReadList(
                    Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any,
                    ",");

                if (semData == null || semData.Length == 0)
                    throw new Exception("SEM result is empty");

                // 3. Log dữ liệu để kiểm tra firmware FSV30
                Log("SEM Raw Count = " + semData.Length);

                Log("SEM Raw Data = " +
                    string.Join(", ", semData.Select(x =>
                        Convert.ToString(x, CultureInfo.InvariantCulture))));

                // Giả định setup có 6 ranges, 11 fields/range.
                // Cần đối chiếu với kết quả thực tế trên máy.
                const int fieldsPerRange = 11;
                const int expectedRanges = 6;

                if (semData.Length != expectedRanges * fieldsPerRange)
                {
                    throw new Exception(
                        "Unexpected SEM result format: " +
                        semData.Length + " fields");
                }

                double[] limits = new double[expectedRanges];
                double[] powers = new double[expectedRanges];

                // 4. Đọc Delta Limit và Absolute Power
                for (int i = 0; i < expectedRanges; i++)
                {
                    int index = i * fieldsPerRange;

                    powers[i] = Convert.ToDouble(
                        semData[index + 5],
                        CultureInfo.InvariantCulture);

                    limits[i] = Convert.ToDouble(
                        semData[index + 7],
                        CultureInfo.InvariantCulture);

                    if (double.IsNaN(powers[i]) ||
                        double.IsInfinity(powers[i]) ||
                        Math.Abs(powers[i]) >= 1e30 ||
                        double.IsNaN(limits[i]) ||
                        double.IsInfinity(limits[i]) ||
                        Math.Abs(limits[i]) >= 1e30)
                    {
                        throw new Exception(
                            "Invalid SEM data at range " + (i + 1));
                    }

                    Log($"SEM Range {i + 1}: " +
                        $"Power = {powers[i]:F2} dBm, " +
                        $"Delta Limit = {limits[i]:F2} dB");
                }

                double worstDelta = limits.Max();

                // 5. Kiểm tra kết quả PASS/FAIL của máy
                fsv.WriteString("CALC:LIM:FAIL?", true);
                string limitCheck = fsv.ReadString().Trim();

                if (limitCheck != "0" && limitCheck != "1")
                    throw new Exception("Invalid SEM limit check");

                // Đối chiếu dấu Delta Limit với trạng thái máy
                if ((worstDelta > 0) != (limitCheck == "1"))
                {
                    throw new Exception(
                        "SEM Delta Limit and instrument status mismatch");
                }

                // Cách ghép range giống code FSW26 cũ
                absPwr1 = Math.Max(powers[2], powers[3]);
                absPwr2 = Math.Max(powers[1], powers[4]);
                absPwr3 = Math.Max(powers[0], powers[5]);

                semLimit = worstDelta;
                // Tính Tx Power từ kết quả SEM
                double txPower = powers[0] -
                    Convert.ToDouble(
                        semData[6],
                        CultureInfo.InvariantCulture);

                SEMTxPower = txPower.ToString(
                    "F2", CultureInfo.InvariantCulture);

                Log($"FSV30 SEM TX Power = {SEMTxPower} dBm");
                try
                {
                    mainForm.SaveSEMDetailCsv(
                        port,
                        TM,
                        semData,
                        semLimit,
                        limitCheck == "0" ? "PASS" : "FAIL");
                }
                catch (Exception csvEx)
                {
                    Log("Save SEM CSV: FAIL! " + csvEx.Message,
                        LogLevel.ERROR);

                    SEMTxPower = "ERROR";
                }

                Log($"FSV30 SEM Port {port}, {TM}: " +
                    $"Worst Delta = {semLimit:F2} dB, " +
                    $"Result = {(limitCheck == "0" ? "PASS" : "FAIL")}");
            }
            catch (Exception ex)
            {
                absPwr1 = double.NaN;
                absPwr2 = double.NaN;
                absPwr3 = double.NaN;
                semLimit = double.NaN;

                Log("FSV30 SEM measurement: ERROR! " +
                    ex.Message, LogLevel.ERROR);
            }
            finally
            {
                fsv.IO.Timeout = oldTimeout;
            }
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

        public void LoadOutputPowerSetup(string BW)
        {
            if (mainForm.measurementBackgroundWorker.CancellationPending)
                return;

            int oldTimeout = fsv.IO.Timeout;

            try
            {
                if (BW != "50")
                    throw new Exception(
                        "POWER setup only supports 50MHz");

                fsv.IO.Timeout = 60000;

                fsv.WriteString("ABOR", true);

                fsv.WriteString(
                    @"MMEM:LOAD:STAT 1,'C:\R_S\Instr\user\NR5G\Viettel_N40_50MHz\POWER_50MHz.dfl'",
                    true);

                fsv.WriteString("*OPC?", true);

                if (fsv.ReadString().Trim() != "1")
                    throw new Exception("POWER setup not completed");

                fsv.WriteString("INIT:CONT OFF", true);

                Log("FSV30: Recall POWER 50MHz.dfl successfully",
                    LogLevel.SUCCESS);
            }
            catch (Exception ex)
            {
                Log("FSV30 Load Output Power: ERROR! " +
                    ex.Message, LogLevel.ERROR);

                throw;
            }
            finally
            {
                fsv.IO.Timeout = oldTimeout;
            }
        }


        public void TXPower(int port, BBU bbu, out string power)
        {
            power = "ERROR";

            if (mainForm.measurementBackgroundWorker.CancellationPending)
                return;

            int oldTimeout = fsv.IO.Timeout;
            CultureInfo ci = CultureInfo.InvariantCulture;

            try
            {
                fsv.IO.Timeout = 60000;

                // Dừng sweep cũ
                fsv.WriteString("ABOR", true);

                // Chuyển sang Single Sweep
                fsv.WriteString("INIT:CONT OFF", true);

                // Đảm bảo đo đủ 10 sweep
                fsv.WriteString("SWE:COUN 10", true);

                // Bắt đầu phép đo mới và chờ hoàn thành
                fsv.WriteString("INIT;*OPC?", true);

                string opc = fsv.ReadString().Trim();

                if (opc != "1")
                    throw new Exception("Power sweep not completed");

                if (mainForm.measurementBackgroundWorker.CancellationPending)
                    return;

                // Đọc kết quả Channel Power
                fsv.WriteString(
                    "CALC:MARK:FUNC:POW:RES? CPOW", true);

                string rawPower = fsv.ReadString().Trim();

                Log("FSV30 Power Raw = " + rawPower);

                double txPower;

                if (!double.TryParse(
                        rawPower,
                        NumberStyles.Float,
                        ci,
                        out txPower))
                {
                    throw new Exception(
                        "Invalid Channel Power: " + rawPower);
                }

                if (double.IsNaN(txPower) ||
                    double.IsInfinity(txPower) ||
                    Math.Abs(txPower) >= 1e30)
                {
                    throw new Exception("Invalid TX Power value");
                }

                // Giữ độ chính xác gốc để đánh giá PASS/FAIL
                power = txPower.ToString("G17", ci);

                Log("========== FSV30 OUTPUT POWER ==========\n" +
                    "Port       : P" + port + "\n" +
                    "TX Power   : " + txPower.ToString("F2", ci) +
                    " dBm\n" +
                    "========================================");
            }
            catch (Exception ex)
            {
                power = "ERROR";

                Log("FSV30 TX Power: FAIL! " +
                    ex.Message, LogLevel.ERROR);
            }
            finally
            {
                fsv.IO.Timeout = oldTimeout;
            }
        }

        public void ACLRPower(int port, string TM, out string powMeas,out string power, out string aclrAdjLower, out string aclrAdjUpper, out string aclrAlt1Lower, out string aclrAlt1Upper)
        {
            //string[] data = new string[] { "TXPOWER", "LOWER ABS ADJ", "UPPER ABS ADJ", "LOWER ADJ", "UPPER ADJ", "LOWER ABS ALT", "UPPER ABS ALT", "LOWER ALT", "UPPER ALT", "ACLR", "Worst Abs Power" };
            string[] data = new string[]
{
    "TXPOWER",
    "LOWER ABS ADJ",
    "UPPER ABS ADJ",
    "LOWER ADJ",
    "UPPER ADJ",
    "LOWER ABS ALT",
    "UPPER ABS ALT",
    "LOWER ALT",
    "UPPER ALT",
    "ACLR",
    "Worst Abs Power"
};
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
                //        string[] result =
                //{
                //    worstAclr.ToString(System.Globalization.CultureInfo.InvariantCulture)
                //};
                //        string[] power_result =
                //{
                //    power.ToString(System.Globalization.CultureInfo.InvariantCulture)
                //};
                //        mainForm.DLCsvRecord(data, fsv30_aclr, power_result, "ACLR", TM, fsv30_aclr.Length, result.Length, port);


                CultureInfo ci = CultureInfo.InvariantCulture;

                // 5 giá trị đo thực tế từ FSV30
                object[] csvValues = new object[]
                {
    Convert.ToDouble(fsv30_aclr[0], ci).ToString("F2", ci),
    adjLower.ToString("F2", ci),
    adjUpper.ToString("F2", ci),
    altLower.ToString("F2", ci),
    altUpper.ToString("F2", ci)
                };

                // 3 giá trị tính toán
                string[] result = new string[]
                {
    worstAdj.ToString("F2", ci),
    worstAlt.ToString("F2", ci),
    Math.Abs(worstAclr).ToString("F2", ci)
                };

                // Lưu kết quả CSV
                mainForm.DLCsvRecord(
                    data,
                    csvValues,
                    result,
                    "ACLR",
                    TM,
                    csvValues.Length,
                    result.Length,
                    port);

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
