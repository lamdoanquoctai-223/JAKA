using System.Diagnostics;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using jakaApi;
using jkType;
//Phuc da o day
//hi
namespace WpfApp1
{
    public partial class MainWindow : Window
    {
        int handle = 0;
        bool connected = false;
        CancellationTokenSource? cts; // SỬA: Thêm '?' để cho phép trường này có thể null

        public MainWindow()
        {
            InitializeComponent();
        }

        // Thiết lập môi trường
        void SetEnvironment()
        {
            string cur_path = Environment.CurrentDirectory;
            string[] paths = cur_path.Split("WpfApp");
            var path = Environment.GetEnvironmentVariable("PATH");
            Environment.SetEnvironmentVariable("PATH",
                System.IO.Path.Join(paths[0], "out\\shared\\Release\\") + ";" + path);
        }

        // ==============================
        // 🔌 Sự kiện nút bấm
        // ==============================

        private void btnConnect_Click(object sender, RoutedEventArgs e)
        {
            SetEnvironment();
            string ip = txtIp.Text.Trim();

            int ret = jakaAPI.create_handler(ip, ref handle);
            if (ret == 0)
            {
                lblStatus.Text = $"✅ Đã kết nối: {ip}";
                btnConnect.Visibility = Visibility.Hidden;
                btnnotConnect.Visibility = Visibility.Visible;
                lblStatus.Foreground = System.Windows.Media.Brushes.LightGreen;
                connected = true;

                //StartRealtimeUpdate(); // ✅ bắt đầu cập nhật trạng thái
            }
            else
            {
                lblStatus.Text = $"❌ Kết nối thất bại ({ret})";
                lblStatus.Foreground = System.Windows.Media.Brushes.Red;
            }
        }

        private void btnnotConnect_Click(object sender, RoutedEventArgs e)
        {
            SetEnvironment();
            string ip = txtIp.Text.Trim();

            // Hủy luồng cập nhật trước
            cts?.Cancel();

            int ret = jakaAPI.destory_handler(ref handle);
            if (ret == 0)
            {
                lblStatus.Text = $"Chưa kết nối: {ip}";
                btnConnect.Visibility = Visibility.Visible;
                btnnotConnect.Visibility = Visibility.Hidden;
                lblStatus.Foreground = System.Windows.Media.Brushes.Orange;
                connected = false; // <-- Sửa: Đặt là false khi ngắt kết nối
                handle = 0; // <-- Sửa: Reset handle

                // <-- Sửa: Xóa giá trị góc khớp cũ
                txtCurJ1.Text = "0.00";
                txtCurJ2.Text = "0.00";
                txtCurJ3.Text = "0.00";
                txtCurJ4.Text = "0.00";
                txtCurJ5.Text = "0.00";
                txtCurJ6.Text = "0.00";

                // <-- THÊM MỚI: Xóa giá trị TCP cũ
                txtCurX.Text = "0.00";
                txtCurY.Text = "0.00";
                txtCurZ.Text = "0.00";
                txtCurRx.Text = "0.00";
                txtCurRy.Text = "0.00";
                txtCurRz.Text = "0.00";
            }
            else
            {
                lblStatus.Text = $"❌ Ngắt kết nối thất bại ({ret})";
                lblStatus.Foreground = System.Windows.Media.Brushes.Red;
            }
        }


        private void btnPowerOn_Click(object sender, RoutedEventArgs e)
        {
            if (!connected) return;
            jakaAPI.power_on(ref handle);
        }

        private void btnPowerOff_Click(object sender, RoutedEventArgs e)
        {
            if (!connected) return;
            jakaAPI.power_off(ref handle);
        }

        private void btnEnable_Click(object sender, RoutedEventArgs e)
        {
            if (!connected) return;
            jakaAPI.enable_robot(ref handle);
        }

        private void btnDisable_Click(object sender, RoutedEventArgs e)
        {
            if (!connected) return;
            jakaAPI.disable_robot(ref handle);
        }

        private void btnMove_Click(object sender, RoutedEventArgs e)
        {
            if (!connected) return;

            JKTYPE.JointValue joint = new JKTYPE.JointValue();
            joint.jVal = new double[6];
            try
            {
                joint.jVal[0] = double.Parse(txtJ1.Text) * Math.PI / 180;
                joint.jVal[1] = double.Parse(txtJ2.Text) * Math.PI / 180;
                joint.jVal[2] = double.Parse(txtJ3.Text) * Math.PI / 180;
                joint.jVal[3] = double.Parse(txtJ4.Text) * Math.PI / 180;
                joint.jVal[4] = double.Parse(txtJ5.Text) * Math.PI / 180;
                joint.jVal[5] = double.Parse(txtJ6.Text) * Math.PI / 180;
            }
            catch
            {
                MessageBox.Show("⚠️ Vui lòng nhập số hợp lệ cho các joint (độ)!");
                return;
            }

            // <-- Sửa: Đổi 'true' (block) thành 'false' (non-block) để giao diện không bị đơ
            int ret = jakaAPI.joint_move(ref handle, ref joint, JKTYPE.MoveMode.ABS, false, 20); //move
            if (ret != 0)
                MessageBox.Show($"❌ Lỗi di chuyển (mã {ret})");
        }

        // ==============================
        // 🛑 30/10/2025: DỪNG KHẨN CẤP (motion_abort)
        // ==============================

        /// <summary>
        /// Xử lý sự kiện nhấn nút Dừng khẩn cấp
        /// Gọi API motion_abort
        /// </summary>
        private void btnAbort_Click(object sender, RoutedEventArgs e)
        {
            if (!connected) return;

            // Gọi hàm API để dừng chuyển động
            int ret = jakaAPI.motion_abort(ref handle);

            if (ret == 0)
            {
                MessageBox.Show("✅ Chuyển động đã dừng!");
            }
            else
            {
                MessageBox.Show($"❌ Lỗi khi dừng chuyển động (mã {ret})");
            }
        }


        // ==============================
        // 🏁 PHẦN MỚI: LINEAR MOVE
        // ==============================
        private void btnLinearMove_Click(object sender, RoutedEventArgs e)
        {
            if (!connected) return;

            JKTYPE.CartesianPose pose = new JKTYPE.CartesianPose();

            try
            {
                // Vị trí (mm)
                pose.tran.x = double.Parse(txtX.Text);
                pose.tran.y = double.Parse(txtY.Text);
                pose.tran.z = double.Parse(txtZ.Text);

                // Hướng (độ -> rad)
                pose.rpy.rx = double.Parse(txtRx.Text) * Math.PI / 180;
                pose.rpy.ry = double.Parse(txtRy.Text) * Math.PI / 180;
                pose.rpy.rz = double.Parse(txtRz.Text) * Math.PI / 180;
            }
            catch
            {
                MessageBox.Show("⚠️ Vui lòng nhập số hợp lệ cho X,Y,Z (mm) và Rx,Ry,Rz (độ)!");
                return;
            }

            // Tốc độ (ví dụ: 50 mm/s), false = non-blocking
            int ret = jakaAPI.linear_move(ref handle, ref pose, JKTYPE.MoveMode.ABS, false, 50);

            if (ret != 0)
                MessageBox.Show($"❌ Lỗi di chuyển Linear (mã {ret})");
        }









        // ==============================
        // 🛠️ PHẦN MỚI: SET TOOL ID
        // ==============================
        private void btnSetToolID_Click(object sender, RoutedEventArgs e)
        {
            if (!connected) return;

            int toolId;
            try
            {
                toolId = int.Parse(txtToolID.Text);
                // Tài liệu SDK quy định ID công cụ từ 0 (mặt bích) đến 10
                if (toolId < 0 || toolId > 10)
                {
                    MessageBox.Show("⚠️ Vui lòng nhập Tool ID trong khoảng 0-10.\n(0 là tâm mặt bích).", "Lỗi đầu vào");
                    return;
                }
            }
            catch
            {
                MessageBox.Show("⚠️ Vui lòng nhập Tool ID là một số nguyên hợp lệ!", "Lỗi đầu vào");
                return;
            }

            // Gọi API C# để thiết lập ID công cụ đang sử dụng
            int ret = jakaAPI.set_tool_id(ref handle, toolId);

            if (ret == 0) // ERR_SUCC là 0
            {
                MessageBox.Show($"✅ Đã đặt Tool ID thành công: {toolId}");
            }
            else
            {
                MessageBox.Show($"❌ Lỗi khi đặt Tool ID (mã {ret})");
            }
        }



        // ==============================
        // 📡 Cập nhật góc thực tế liên tục
        // ==============================

        //// ***** HÀM ĐÃ SỬA LỖI (KHÔI PHỤC LẠI LOGIC IN DOT_Q) *****
        //void StartRealtimeUpdate()
        //{
        //    cts = new CancellationTokenSource();

        //    Task.Run(() =>
        //    {
        //        // Biến trạng thái robot
        //        JKTYPE.RobotStatus status = new JKTYPE.RobotStatus();
        //        JKTYPE.CartesianPose tcpPose = new JKTYPE.CartesianPose();
        //        double[] deg = new double[6]; // Lưu góc khớp (độ)
        //        double[] tcpPos = new double[3]; // Lưu vị trí TCP (mm)
        //        double[] tcpRpy = new double[3]; // Lưu hướng TCP (độ)

        //        // =================================================================
        //        // BIẾN ĐỂ TÍNH VẬN TỐC (DOT_Q)
        //        // =================================================================
        //        double[] q_previous = new double[6];      // Vị trí khớp (rad) lần trước
        //        double[] q_dot_rad_s = new double[6];     // Vận tốc khớp (rad/s)
        //        double[] q_dot_deg_s = new double[6];     // Vận tốc khớp (deg/s) - để hiển thị
        //        double[] q_dot_last_printed_deg_s = new double[6];

        //        // =================================================================
        //        // BIẾN ĐỂ TÍNH VẬN TỐC TCP (v)
        //        // =================================================================
        //        JKTYPE.CartesianPose tcpPose_previous = new JKTYPE.CartesianPose(); // Vị trí TCP lần trước
        //        double[] v_tcp_m_s = new double[3];     // Vận tốc tuyến tính (mm/s)
        //        double[] w_tcp_rad_s = new double[3];   // Vận tốc góc (rad/s)
        //        double[] w_tcp_deg_s = new double[3];   // Vận tốc góc (deg/s) - để hiển thị
        //        double[] v_last_printed_m_s = new double[3];
        //        double[] w_last_printed_deg_s = new double[3];
        //        // =================================================================

        //        // Biến chung
        //        DateTime time_previous = DateTime.Now;  // Thời gian của lần lặp trước
        //        bool is_first_run = true;                 // Cờ để bỏ qua tính toán ở lần lặp đầu tiên


        //        while (!cts.Token.IsCancellationRequested)
        //        {
        //            if (!connected)
        //            {
        //                Thread.Sleep(500);
        //                continue;
        //            }

        //            DateTime time_current = DateTime.Now; // 1. Lấy thời gian hiện tại
        //            int retStatus = jakaAPI.get_robot_status(ref handle, ref status); // 2. Lấy Trạng thái Robot (q)
        //            int retTcp = jakaAPI.get_tcp_position(ref handle, ref tcpPose); // 3. Lấy Vị trí TCP (p)

        //            // 4. Xử lý dữ liệu nếu lệnh gọi thành công
        //            if (!is_first_run) // Bỏ qua lần lặp đầu tiên
        //            {
        //                double timeStep = (time_current - time_previous).TotalSeconds;
        //                if (timeStep > 0) // Tránh chia cho 0
        //                {
        //                    // 4a. TÍNH VẬN TỐC KHỚP (DOT_Q)
        //                    if (retStatus == 0)
        //                    {
        //                        for (int i = 0; i < 6; i++)
        //                        {
        //                            q_dot_rad_s[i] = (status.joint_position[i] - q_previous[i]) / timeStep;
        //                            q_dot_deg_s[i] = q_dot_rad_s[i] * 180 / Math.PI;
        //                        }

        //                        // *** LOGIC IN DOT_Q (ĐÃ KHÔI PHỤC) ***
        //                        bool has_q_velocity_changed = false;
        //                        double q_velocity_threshold = 0.01;

        //                        for (int i = 0; i < 6; i++)
        //                        {
        //                            if (Math.Abs(q_dot_deg_s[i] - q_dot_last_printed_deg_s[i]) > q_velocity_threshold)
        //                            {
        //                                has_q_velocity_changed = true;
        //                                break;
        //                            }
        //                        }

        //                        if (has_q_velocity_changed)
        //                        {
        //                            Debug.WriteLine($"Vận tốc Khớp (deg/s): " +
        //                                            $"J1={q_dot_deg_s[0]:F2}, " +
        //                                            $"J2={q_dot_deg_s[1]:F2}, " +
        //                                            $"J3={q_dot_deg_s[2]:F2}, " +
        //                                            $"J4={q_dot_deg_s[3]:F2}, " +
        //                                            $"J5={q_dot_deg_s[4]:F2}, " +
        //                                            $"J6={q_dot_deg_s[5]:F2}");

        //                            Array.Copy(q_dot_deg_s, q_dot_last_printed_deg_s, 6);
        //                        }
        //                    }

        //                    // =================================================================
        //                    // 4b. TÍNH VẬN TỐC TCP (v)
        //                    // =================================================================
        //                    if (retTcp == 0)
        //                    {
        //                        // Vận tốc tuyến tính v = (p_hiện_tại - p_trước_đó) / delta_t
        //                        v_tcp_m_s[0] = (tcpPose.tran.x - tcpPose_previous.tran.x) / timeStep;
        //                        v_tcp_m_s[1] = (tcpPose.tran.y - tcpPose_previous.tran.y) / timeStep;
        //                        v_tcp_m_s[2] = (tcpPose.tran.z - tcpPose_previous.tran.z) / timeStep;

        //                        // Vận tốc góc omega (rad/s)
        //                        w_tcp_rad_s[0] = (tcpPose.rpy.rx - tcpPose_previous.rpy.rx) / timeStep;
        //                        w_tcp_rad_s[1] = (tcpPose.rpy.ry - tcpPose_previous.rpy.ry) / timeStep;
        //                        w_tcp_rad_s[2] = (tcpPose.rpy.rz - tcpPose_previous.rpy.rz) / timeStep;

        //                        // Chuyển đổi vận tốc góc sang deg/s để hiển thị
        //                        w_tcp_deg_s[0] = w_tcp_rad_s[0] * 180 / Math.PI;
        //                        w_tcp_deg_s[1] = w_tcp_rad_s[1] * 180 / Math.PI;
        //                        w_tcp_deg_s[2] = w_tcp_rad_s[2] * 180 / Math.PI;

        //                        // Logic chỉ in ra Debug nếu vận tốc thay đổi
        //                        bool has_v_changed = false;
        //                        double v_threshold_mm = 0.1; // Ngưỡng 0.1 mm/s
        //                        double w_threshold_deg = 0.1; // Ngưỡng 0.1 deg/s

        //                        for (int i = 0; i < 3; i++)
        //                        {
        //                            if (Math.Abs(v_tcp_m_s[i] - v_last_printed_m_s[i]) > v_threshold_mm ||
        //                                Math.Abs(w_tcp_deg_s[i] - w_last_printed_deg_s[i]) > w_threshold_deg)
        //                            {
        //                                has_v_changed = true;
        //                                break;
        //                            }
        //                        }

        //                        if (has_v_changed)
        //                        {
        //                            Debug.WriteLine($"Vận tốc TCP: " +
        //                                            $"Vx={v_tcp_m_s[0]:F2} (mm/s), " +
        //                                            $"Vy={v_tcp_m_s[1]:F2} (mm/s), " +
        //                                            $"Vz={v_tcp_m_s[2]:F2} (mm/s) | " +
        //                                            $"Wx={w_tcp_deg_s[0]:F2} (deg/s), " +
        //                                            $"Wy={w_tcp_deg_s[1]:F2} (deg/s), " +
        //                                            $"Wz={w_tcp_deg_s[2]:F2} (deg/s)");

        //                            // Cập nhật giá trị đã in lần cuối
        //                            Array.Copy(v_tcp_m_s, v_last_printed_m_s, 3);
        //                            Array.Copy(w_tcp_deg_s, w_last_printed_deg_s, 3);
        //                        }
        //                    }
        //                    // =================================================================
        //                }
        //            }

        //            // 4c. Cập nhật trạng thái 'trước đó' cho lần lặp tiếp theo
        //            if (retStatus == 0)
        //                Array.Copy(status.joint_position, q_previous, 6); // Lưu vị trí khớp (rad)

        //            // LƯU TRẠNG THÁI TCP TRƯỚC ĐÓ
        //            if (retTcp == 0)
        //                tcpPose_previous = tcpPose; // Lưu toàn bộ struct CartesianPose

        //            time_previous = time_current; // Lưu thời gian
        //            is_first_run = false;         // Đánh dấu đã qua lần lặp đầu

        //            // 4d. Tính toán Vị trí (q) sang độ (để hiển thị)
        //            if (retStatus == 0)
        //            {
        //                for (int i = 0; i < 6; i++)
        //                    deg[i] = status.joint_position[i] * 180 / Math.PI;
        //            }

        //            // 4e. Tính toán Vị trí (p) sang đơn vị hiển thị
        //            if (retTcp == 0)
        //            {
        //                tcpPos[0] = tcpPose.tran.x;
        //                tcpPos[1] = tcpPose.tran.y;
        //                tcpPos[2] = tcpPose.tran.z;
        //                tcpRpy[0] = tcpPose.rpy.rx * 180 / Math.PI;
        //                tcpRpy[1] = tcpPose.rpy.ry * 180 / Math.PI;
        //                tcpRpy[2] = tcpPose.rpy.rz * 180 / Math.PI;
        //            }

        //            if (cts.Token.IsCancellationRequested) break;

        //            // 5. Cập nhật giao diện (UI)
        //            Dispatcher.Invoke(() =>
        //            {
        //                if (!cts.Token.IsCancellationRequested)
        //                {
        //                    if (retStatus == 0)
        //                    {
        //                        txtCurJ1.Text = $"{deg[0]:F2}";
        //                        txtCurJ2.Text = $"{deg[1]:F2}";
        //                        txtCurJ3.Text = $"{deg[2]:F2}";
        //                        txtCurJ4.Text = $"{deg[3]:F2}";
        //                        txtCurJ5.Text = $"{deg[4]:F2}";
        //                        txtCurJ6.Text = $"{deg[5]:F2}";
        //                    }

        //                    if (retTcp == 0)
        //                    {
        //                        txtCurX.Text = $"{tcpPos[0]:F2}";
        //                        txtCurY.Text = $"{tcpPos[1]:F2}";
        //                        txtCurZ.Text = $"{tcpPos[2]:F2}";
        //                        txtCurRx.Text = $"{tcpRpy[0]:F2}";
        //                        txtCurRy.Text = $"{tcpRpy[1]:F2}";
        //                        txtCurRz.Text = $"{tcpRpy[2]:F2}";
        //                    }
        //                }
        //            });

        //            Thread.Sleep(50); // Giữ 50ms (20Hz)
        //        }
        //    });
        //}
        //// ***** HẾT HÀM ĐƯỢC CẬP NHẬT *****


        protected override void OnClosed(EventArgs e)
        {
            cts?.Cancel();
            if (connected)
            {
                // <-- Sửa: Thêm disable và power_off để tắt an toàn
                jakaAPI.disable_robot(ref handle);
                jakaAPI.power_off(ref handle);
                jakaAPI.destory_handler(ref handle);
                connected = false;
            }
            base.OnClosed(e);
        }
    }
}