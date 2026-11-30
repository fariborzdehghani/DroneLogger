using ScottPlot;
using ScottPlot.Interactivity.UserActionResponses;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using DroneLogger.Model;

namespace DroneLogger.Classes
{
    public class PidPlotter
    {
        MainWindow context;

        private const int MAX_POINTS = 100;
        private int dataPointIndex = 0;
        private double currentX;
        private int pointLimit = MAX_POINTS;
        private Config? recordedConfiguration;
        private double? recordedAltitudeTargetCm;
        private bool batchLoading;
        private bool isPaused;
    // configurable Y axis ranges for Vz (vertical velocity)
    public double VzYMin { get; set; } = -5;
    public double VzYMax { get; set; } = 5;
        // configurable Y axis ranges for altitude and yaw (settable)
        public double AltitudeYMin { get; set; } = 0;
        public double AltitudeYMax { get; set; } = 100;
        public double YawYMin { get; set; } = 0;
        public double YawYMax { get; set; } = 360;

        private readonly List<double> rollPidX = new();
        private readonly List<double> rollP = new();
        private readonly List<double> rollI = new();
        private readonly List<double> rollD = new();
        private readonly List<double> rollT = new();

        private readonly List<double> rollX = new();
        private readonly List<double> rollActual = new();
        private readonly List<double> rollTarget = new();

        private readonly List<double> pitchPidX = new();
        private readonly List<double> pitchP = new();
        private readonly List<double> pitchI = new();
        private readonly List<double> pitchD = new();
        private readonly List<double> pitchT = new();

        private readonly List<double> pitchX = new();
        private readonly List<double> pitchActual = new();
        private readonly List<double> pitchTarget = new();

        private readonly List<double> altitudeX = new();
        private readonly List<double> altitudeTargetValues = new();
        private readonly List<double> fusionAltitudeValues = new();
        private readonly List<double> rawAltitudeX = new();
        private readonly List<double> rawAltitudeValues = new();
        private uint? lastRawEchoMs;
        private ScottPlot.Plottables.Scatter? rawAltitudePlotObj;
    private readonly List<double> vzX = new();
    private readonly List<double> vzValues = new();

        private readonly List<double> yawX = new();
        private readonly List<double> yawValues = new();

        private ScottPlot.Plottables.Scatter rollPPlot = null!, rollIPlot = null!, rollDPlot = null!, rollTPlot = null!;
        private ScottPlot.Plottables.Scatter rollActualPlot = null!, rollTargetPlot = null!;
        private ScottPlot.Plottables.Scatter pitchPPlot = null!, pitchIPlot = null!, pitchDPlot = null!, pitchTPlot = null!;
        private ScottPlot.Plottables.Scatter pitchActualPlot = null!, pitchTargetPlot = null!;
        private ScottPlot.Plottables.Scatter yawPlotObj = null!;
    private ScottPlot.Plottables.Scatter vzPlotObj = null!;

        private readonly ScottPlot.WPF.WpfPlot rollPlot;
        private readonly ScottPlot.WPF.WpfPlot pitchPlot;
        private readonly ScottPlot.WPF.WpfPlot rollPIDPlot;
        private readonly ScottPlot.WPF.WpfPlot pitchPIDPlot;
    private readonly ScottPlot.WPF.WpfPlot altitudePlot;
    private readonly ScottPlot.WPF.WpfPlot vzPlot;
    private readonly ScottPlot.WPF.WpfPlot yawPlot;

        public bool IsPaused
        {
            get => isPaused;
            set => isPaused = value;
        }

    public PidPlotter(MainWindow context, ScottPlot.WPF.WpfPlot rollPIDPlot, ScottPlot.WPF.WpfPlot pitchPIDPlot, ScottPlot.WPF.WpfPlot rollPlot, ScottPlot.WPF.WpfPlot pitchPlot, ScottPlot.WPF.WpfPlot altitudePlot, ScottPlot.WPF.WpfPlot vzPlot, ScottPlot.WPF.WpfPlot yawPlot)
        {
            this.context = context;

            this.rollPIDPlot = rollPIDPlot;
            this.pitchPIDPlot = pitchPIDPlot;
            this.rollPlot = rollPlot;
            this.pitchPlot = pitchPlot;
        this.altitudePlot = altitudePlot;
        this.vzPlot = vzPlot;
        this.yawPlot = yawPlot;

            DisableMouseWheelZoom();
            InitializePlots();
        }

        private void DisableMouseWheelZoom()
        {
            ScottPlot.WPF.WpfPlot[] plotControls =
            {
                rollPIDPlot,
                pitchPIDPlot,
                rollPlot,
                pitchPlot,
                altitudePlot,
                vzPlot,
                yawPlot
            };

            foreach (ScottPlot.WPF.WpfPlot plotControl in plotControls)
            {
                plotControl.UserInputProcessor.RemoveAll<MouseWheelZoom>();
            }
        }

        private void InitializePlots()
        {
            // Roll PID plot
            rollPPlot = rollPIDPlot.Plot.Add.Scatter(rollPidX, rollP);
            rollPPlot.LegendText = "P";
            rollPPlot.Color = ScottPlot.Colors.Red;

            rollIPlot = rollPIDPlot.Plot.Add.Scatter(rollPidX, rollI);
            rollIPlot.LegendText = "I";
            rollIPlot.Color = ScottPlot.Colors.Green;

            rollDPlot = rollPIDPlot.Plot.Add.Scatter(rollPidX, rollD);
            rollDPlot.LegendText = "D";
            rollDPlot.Color = ScottPlot.Colors.Blue;

            rollTPlot = rollPIDPlot.Plot.Add.Scatter(rollPidX, rollT);
            rollTPlot.LegendText = "T";
            rollTPlot.Color = ScottPlot.Colors.Black;

            rollActualPlot = rollPlot.Plot.Add.Scatter(rollX, rollActual);
            rollActualPlot.LegendText = "Actual";
            rollActualPlot.Color = ScottPlot.Colors.Purple;

            rollTargetPlot = rollPlot.Plot.Add.Scatter(rollX, rollTarget);
            rollTargetPlot.LegendText = "Target";
            rollTargetPlot.Color = ScottPlot.Colors.Orange;

            rollPlot.Plot.Legend.IsVisible = true;
            rollPlot.Plot.Legend.Alignment = Alignment.UpperLeft;

            rollPIDPlot.Plot.Legend.IsVisible = true;
            rollPIDPlot.Plot.Legend.Alignment = Alignment.UpperLeft;

            // Pitch PID plot
            pitchPPlot = pitchPIDPlot.Plot.Add.Scatter(pitchPidX, pitchP);
            pitchPPlot.LegendText = "P";
            pitchPPlot.Color = ScottPlot.Colors.Red;

            pitchIPlot = pitchPIDPlot.Plot.Add.Scatter(pitchPidX, pitchI);
            pitchIPlot.LegendText = "I";
            pitchIPlot.Color = ScottPlot.Colors.Green;

            pitchDPlot = pitchPIDPlot.Plot.Add.Scatter(pitchPidX, pitchD);
            pitchDPlot.LegendText = "D";
            pitchDPlot.Color = ScottPlot.Colors.Blue;

            pitchTPlot = pitchPIDPlot.Plot.Add.Scatter(pitchPidX, pitchT);
            pitchTPlot.LegendText = "T";
            pitchTPlot.Color = ScottPlot.Colors.Black;

            pitchActualPlot = pitchPlot.Plot.Add.Scatter(pitchX, pitchActual);
            pitchActualPlot.LegendText = "Actual";
            pitchActualPlot.Color = ScottPlot.Colors.Purple;

            pitchTargetPlot = pitchPlot.Plot.Add.Scatter(pitchX, pitchTarget);
            pitchTargetPlot.LegendText = "Target";
            pitchTargetPlot.Color = ScottPlot.Colors.Orange;

            pitchPlot.Plot.Legend.IsVisible = true;
            pitchPlot.Plot.Legend.Alignment = Alignment.UpperLeft;

            pitchPIDPlot.Plot.Legend.IsVisible = true;
            pitchPIDPlot.Plot.Legend.Alignment = Alignment.UpperLeft;

            // Altitude plot
            var targetAltitude = altitudePlot.Plot.Add.Scatter(altitudeX, altitudeTargetValues);
            targetAltitude.LegendText = "Target";
            targetAltitude.Color = ScottPlot.Colors.Green;
            targetAltitude.MarkerSize = 0;
            var fusionAltitude = altitudePlot.Plot.Add.Scatter(altitudeX, fusionAltitudeValues);
            fusionAltitude.LegendText = "Fusion altitude";
            fusionAltitude.Color = ScottPlot.Colors.CornflowerBlue;
            fusionAltitude.MarkerSize = 0;
            altitudePlot.Plot.YLabel("cm");
            altitudePlot.Plot.Legend.IsVisible = true;
            altitudePlot.Plot.Legend.Alignment = Alignment.UpperLeft;
            // enforce fixed Y range for altitude
            altitudePlot.Plot.Axes.SetLimits(0, MAX_POINTS, AltitudeYMin, AltitudeYMax);

            // Vz plot (vertical velocity)
            vzPlotObj = vzPlot.Plot.Add.Scatter(vzX, vzValues);
            vzPlotObj.LegendText = "Vz";
            vzPlotObj.Color = ScottPlot.Colors.Teal;
            vzPlot.Plot.Legend.IsVisible = true;
            vzPlot.Plot.Legend.Alignment = Alignment.UpperLeft;
            // enforce fixed Y range for Vz
            vzPlot.Plot.Axes.SetLimits(0, MAX_POINTS, VzYMin, VzYMax);

            // Yaw plot
            yawPlotObj = yawPlot.Plot.Add.Scatter(yawX, yawValues);
            yawPlotObj.LegendText = "Yaw";
            yawPlotObj.Color = ScottPlot.Colors.MediumPurple;
            yawPlot.Plot.Legend.IsVisible = true;
            yawPlot.Plot.Legend.Alignment = Alignment.UpperLeft;
            // enforce fixed Y range for yaw
            yawPlot.Plot.Axes.SetLimits(0, MAX_POINTS, YawYMin, YawYMax);
        }

        public void UpdatePlots(LogData dataPoint, double? configuredAltitudeTargetCm = null)
        {
            if (isPaused)
                return;

            // Batch all plot updates before refreshing
            currentX = recordedConfiguration != null ? dataPoint.elapsed_ms / 1000.0 : dataPointIndex;
            UpdateRollData(dataPoint);
            UpdatePitchData(dataPoint);
            UpdateAltitudeData(dataPoint, configuredAltitudeTargetCm);

            // Single refresh for all plots
            if (!batchLoading) RefreshPlots();

            dataPointIndex++;
        }

        public void BeginRecordedLog(FlightLogSession session)
        {
            Reset();
            recordedConfiguration = session.Configuration;
            recordedAltitudeTargetCm = session.ConfiguredAltitudeTargetCm;
            pointLimit = FlightLogProtocol.Capacity;
        }

        public void LoadRecordedLog(FlightLogSession session, int? sampleCount = null)
        {
            BeginRecordedLog(session);
            batchLoading = true;
            try { foreach (var sample in session.Samples.Take(sampleCount ?? session.Samples.Count)) UpdatePlots(sample); }
            finally { batchLoading = false; }
            RefreshPlots();
        }

        private void RefreshPlots()
        {
            foreach (var plot in new[] { rollPIDPlot, pitchPIDPlot, rollPlot, pitchPlot, altitudePlot, vzPlot, yawPlot })
            {
                if (recordedConfiguration != null)
                {
                    plot.Plot.Axes.AutoScale();
                    // ScottPlot requires a nonzero X span, even for a single event.
                    plot.Plot.Axes.SetLimitsX(0, Math.Max(0.1, currentX));
                }
                plot.Plot.XLabel(recordedConfiguration != null ? "Time (s)" : "Sample");
                plot.Refresh();
            }
        }

        private void UpdateRollData(LogData dataPoint)
        {
            AddPIDPoint(
                currentX,
                dataPoint.roll_p, dataPoint.roll_i, dataPoint.roll_d, dataPoint.roll_total,
                rollPidX, rollP, rollI, rollD, rollT,
                rollPIDPlot);

            AddAnglePoint(
                currentX,
                dataPoint.roll,
                recordedConfiguration?.TargetRoll ?? ParseTarget(context.txt_TargetRoll.Text),
                rollX,
                rollActual,
                rollTarget,
                rollActualPlot,
                rollTargetPlot,
                rollPlot);
        }

        private void UpdatePitchData(LogData dataPoint)
        {
            AddPIDPoint(
                currentX,
                dataPoint.pitch_p, dataPoint.pitch_i, dataPoint.pitch_d, dataPoint.pitch_total,
                pitchPidX, pitchP, pitchI, pitchD, pitchT,
                pitchPIDPlot);

            AddAnglePoint(
                currentX,
                dataPoint.pitch,
                recordedConfiguration?.TargetPitch ?? ParseTarget(context.txt_TargetPitch.Text),
                pitchX,
                pitchActual,
                pitchTarget,
                pitchActualPlot,
                pitchTargetPlot,
                pitchPlot);
            AddYawAndVzPoint(currentX, dataPoint.Vz_valid == 1 ? dataPoint.Vz : double.NaN,
                dataPoint.yaw, vzX, vzValues, yawX, yawValues, vzPlot, yawPlot);
        }

        private static double ParseTarget(string text) => double.TryParse(text, out double value) ? value : 0;

        private void UpdateAltitudeData(LogData sample, double? configuredAltitudeTargetCm)
        {
            double? target = recordedConfiguration != null ? recordedAltitudeTargetCm : configuredAltitudeTargetCm;
            if (!target.HasValue && recordedConfiguration == null &&
                double.TryParse(context.txt_TakeoffAltitude.Text, out double entered) && double.IsFinite(entered) && entered > 0)
                target = entered;

            altitudeX.Add(currentX);
            altitudeTargetValues.Add(target ?? (sample.altitude_target > 0 ? sample.altitude_target : double.NaN));
            fusionAltitudeValues.Add(sample.fusion_height_cm is double fused && double.IsFinite(fused)
                ? fused : double.NaN);
            if (altitudeX.Count > pointLimit)
            {
                altitudeX.RemoveAt(0);
                altitudeTargetValues.RemoveAt(0);
                fusionAltitudeValues.RemoveAt(0);
            }

            if (sample.srf05_last_echo_ms != lastRawEchoMs)
            {
                double echoX = currentX;
                double rawCm;
                bool hasEcho = recordedConfiguration == null
                    ? sample.TryGetRawSrf05Distance(out rawCm)
                    : sample.TryGetRawSrf05Echo(out echoX, out rawCm);
                if (hasEcho)
                {
                    lastRawEchoMs = sample.srf05_last_echo_ms;
                    rawAltitudeX.Add(echoX);
                    rawAltitudeValues.Add(rawCm);
                    if (rawAltitudePlotObj == null)
                    {
                        rawAltitudePlotObj = altitudePlot.Plot.Add.Scatter(rawAltitudeX, rawAltitudeValues);
                        rawAltitudePlotObj.LegendText = "Raw SRF05";
                        rawAltitudePlotObj.Color = ScottPlot.Colors.DarkOrange;
                        rawAltitudePlotObj.MarkerSize = 3;
                        rawAltitudePlotObj.LineWidth = 1;
                    }
                }
            }

            while (rawAltitudeX.Count > 0 && rawAltitudeX[0] < altitudeX[0])
            {
                rawAltitudeX.RemoveAt(0);
                rawAltitudeValues.RemoveAt(0);
            }

            if (recordedConfiguration == null)
            {
                var axes = altitudePlot.Plot.Axes;
                axes.AutoScaleY();
                var limits = axes.GetLimits();
                axes.SetLimits(altitudeX[0], currentX + 1,
                    Math.Min(AltitudeYMin, limits.Bottom), Math.Max(AltitudeYMax, limits.Top));
            }
        }

        private void AddYawAndVzPoint(
            double index,
            double vz,
            double yaw,
            List<double> vzXList, List<double> vzList,
            List<double> yawXList, List<double> yawList,
            ScottPlot.WPF.WpfPlot vzPlotControl, ScottPlot.WPF.WpfPlot yawPlotControl)
        {
            // Yaw
            yawXList.Add(index);
            yawList.Add(yaw);

            if (yawXList.Count > pointLimit)
            {
                yawXList.RemoveAt(0);
                yawList.RemoveAt(0);
            }

            double minYawX = yawXList.Count > 0 ? yawXList[0] : 0;
            double maxYawX = yawXList.Count > 0 ? yawXList[^1] : MAX_POINTS;

            // Use configurable fixed Y range for yaw
            yawPlotControl.Plot.Axes.SetLimits(minYawX, maxYawX + 1, YawYMin, YawYMax);

            // Vz
            vzXList.Add(index);
            vzList.Add(vz);

            if (vzXList.Count > pointLimit)
            {
                vzXList.RemoveAt(0);
                vzList.RemoveAt(0);
            }

            double minVzX = vzXList.Count > 0 ? vzXList[0] : 0;
            double maxVzX = vzXList.Count > 0 ? vzXList[^1] : MAX_POINTS;

            // Use configurable fixed Y range for Vz
            vzPlotControl.Plot.Axes.SetLimits(minVzX, maxVzX + 1, VzYMin, VzYMax);
        }

        private void AddPIDPoint(
            double index,
            double kp, double ki, double kd, double total, // add total parameter
            List<double> xList,
            List<double> pList, List<double> iList, List<double> dList, List<double> tList,
            ScottPlot.WPF.WpfPlot plotControl)
        {
            xList.Add(index);
            pList.Add(kp);
            iList.Add(ki);
            dList.Add(kd);
            tList.Add(total); // use total from LogData

            // Maintain MAX_POINTS
            if (xList.Count > pointLimit)
            {
                xList.RemoveAt(0);
                pList.RemoveAt(0);
                iList.RemoveAt(0);
                dList.RemoveAt(0);
                tList.RemoveAt(0);
            }

            // Adjust visible axis range (X: scroll with new data, Y: fixed range)
            double minX = xList.Count > 0 ? xList[0] : 0;
            double maxX = xList.Count > 0 ? xList[^1] : MAX_POINTS;
            plotControl.Plot.Axes.SetLimits(minX, maxX + 1, -6, 6);
        }

        private void AddAnglePoint(
            double index,
            double actual,
            double target,
            List<double> xList,
            List<double> actualList,
            List<double> targetList,
            ScottPlot.Plottables.Scatter actualPlot,
            ScottPlot.Plottables.Scatter targetPlot,
            ScottPlot.WPF.WpfPlot plotControl,
            double yMin = -45,
            double yMax = 45)
        {
            xList.Add(index);
            actualList.Add(actual);
            targetList.Add(target);

            // Maintain MAX_POINTS
            if (xList.Count > pointLimit)
            {
                xList.RemoveAt(0);
                actualList.RemoveAt(0);
                targetList.RemoveAt(0);
            }

            double minX = xList.Count > 0 ? xList[0] : 0;
            double maxX = xList.Count > 0 ? xList[^1] : MAX_POINTS;
            plotControl.Plot.Axes.SetLimits(minX, maxX + 1, yMin, yMax);
        }

        public void Reset()
        {
            recordedConfiguration = null;
            recordedAltitudeTargetCm = null;
            lastRawEchoMs = null;
            rawAltitudePlotObj = null;
            pointLimit = MAX_POINTS;
            currentX = 0;
            dataPointIndex = 0;
            ClearData();
            isPaused = false;  // Ensure plot is not paused after reset

            rollPlot.Plot.Clear();
            rollPlot.Refresh();

            rollPIDPlot.Plot.Clear();
            rollPIDPlot.Refresh();

            pitchPlot.Plot.Clear();
            pitchPlot.Refresh();

            pitchPIDPlot.Plot.Clear();
            pitchPIDPlot.Refresh();

            altitudePlot?.Plot.Clear();
            altitudePlot?.Refresh();

            yawPlot?.Plot.Clear();
            yawPlot?.Refresh();

            vzPlot.Plot.Clear();
            vzPlot.Refresh();

            InitializePlots();
        }

        private void ClearData()
        {
            rollPidX.Clear();
            rollP.Clear();
            rollI.Clear();
            rollD.Clear();
            rollT.Clear();
            rollX.Clear();
            rollActual.Clear();
            rollTarget.Clear();
            pitchPidX.Clear();
            pitchP.Clear();
            pitchI.Clear();
            pitchD.Clear();
            pitchT.Clear();
            pitchX.Clear();
            pitchActual.Clear();
            pitchTarget.Clear();
            altitudeX.Clear();
            altitudeTargetValues.Clear();
            fusionAltitudeValues.Clear();
            rawAltitudeX.Clear();
            rawAltitudeValues.Clear();
            vzX.Clear();
            vzValues.Clear();
            yawX.Clear();
            yawValues.Clear();
        }
    }
}
