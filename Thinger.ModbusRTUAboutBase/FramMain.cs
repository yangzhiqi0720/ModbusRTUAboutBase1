using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Thinger.ModbusRTUAboutBase
{
    public partial class FramMain : Form
    {
        public FramMain()
        {
            InitializeComponent();

        }

        #region 对象
        ModbustRTUBase.ModbusRTU modbusrtu = new ModbustRTUBase.ModbusRTU();


        //运行窗口的时候自动调用的方法
        private void FramMain_Load(object sender, EventArgs e)
        {
            //设置各个属性的默认值
            portNameBox.Items.AddRange(SerialPort.GetPortNames());
            if (portNameBox.Items.Count > 0)
                portNameBox.SelectedIndex = 0;
            BaudRateBox.SelectedIndex = 3;
            dataBItsBox.SelectedIndex = 1;
            ParityBox.SelectedIndex = 0;
            stopBitsBox.SelectedIndex = 0;

            ReadTimeOutBox.Text = "2000";
            WriteTimeOutBox.Text = "2000";
            SleepTimeBox.Text = "25";
            ReceiveTimeOutBox.Text = "5000";
            tbStart.Text = "0";
            nudSlaveId.Value = 1;
            nudLength.Value = 1;
            cboCoilValue.SelectedIndex = 0;
        }
        #endregion
        #region 串口连接
        //串口连接public bool Connect(string portName,int baudRate=9600,
        // Parity parity = Parity.None,int dataBits = 8, StopBits stopBits=StopBits.One)
        private void OpenConnect_Click(object sender, EventArgs e)
        {
            try
            {
                //将用户选择的内容全部转化为正确字段
                //进行数据转化的时候可能会出现异常，这里用FormatException接收
                string portName = portNameBox.Text;
                int baudRate = int.Parse(BaudRateBox.Text);
                int dataBits = int.Parse(dataBItsBox.Text);     
                modbusrtu.ReadTimeOut = int.Parse(ReceiveTimeOutBox.Text);
                modbusrtu.WriteTimeOut = int.Parse(WriteTimeOutBox.Text);
                modbusrtu.ReceiveTimeOut = int.Parse(ReadTimeOutBox.Text);
                modbusrtu.SleepTime = int.Parse(SleepTimeBox.Text);  
                Parity parity = (Parity)Enum.Parse(typeof(Parity), ParityBox.Text);
                StopBits stopBits = (StopBits)Enum.Parse(typeof(StopBits), stopBitsBox.Text);

                //进行连接并判断
                if (modbusrtu.Connect(portName, baudRate, parity, dataBits, stopBits))
                {

                    ConnectCase.Text = "连接状态为：已连接 ";
                    pictureBox.Image = Properties.Resources.green; 
                    //连接成功写入日志
                    SendLog("进行连接操作，连接成功 当前状态:已连接");
                }
                else
                {
                    MessageBox.Show(modbusrtu.ErroReceive.ToString());
                    //连接失败写入日志
                    SendLog("进行连接操作，连接失败 当前状态:未连接");
                }
            }
            catch (FormatException ex)
            {
                MessageBox.Show("数据转化出现问题，请检查连接属性,具体请看:"+ex.Message);
                LogException("串口连接", ex);
            }
            catch(IOException ex)
            {
                MessageBox.Show("串口连接出现问题，具体请看:" + ex.Message);
                LogException("串口连接", ex);
            }
            catch(ArgumentException ex)
            {
                MessageBox.Show("参数出现问题，具体请看" + ex.Message);
                LogException("串口连接", ex);
            }
            catch (Exception ex)
            {
                MessageBox.Show("未知异常,具体请看"+ex.Message);
                LogException("串口连接", ex);
            }
           



        }
        //刷新串口，把填写的信息全部都清零
        private void SerialPortRefresh_Click(object sender, EventArgs e)
        {
            portNameBox.Text = null;
            BaudRateBox.Text = null;
            dataBItsBox.Text = null;
            ReadTimeOutBox.Text = null;
            WriteTimeOutBox.Text = null;
            SleepTimeBox.Text = null;
            ParityBox.Text = null;
            stopBitsBox.Text = null;
            ReceiveTimeOutBox.Text = null;
        }
        //断开串口连接
        private void DisConnect_Click(object sender, EventArgs e)
        {

            modbusrtu.DisConnect();
            ConnectCase.Text = "连接状态为：断开连接 ";
            pictureBox.Image = Properties.Resources.red;
            //断开连接写入日志
            SendLog("进行断开连接操作 当前状态:未连接");
        }
        #endregion

        #region 写入读取操作
        //读取输出线圈
        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                //站地址，起始地址，读取长度
                //字段转化
                byte slaveId = (byte)nudSlaveId.Value;
                ushort start = ushort.Parse(tbStart.Text);
                ushort length = (ushort)nudLength.Value;
                //读取输出线圈  返回一个byte类型的数组
                byte[] result = modbusrtu.ReadOutputCoils(slaveId, start, length);
                //判断是否读取成功
                if (result == null)
                {
                    MessageBox.Show("连接出现问题，请检查");
                    //读取失败写入日志
                    SendLog("进行读取输出线圈操作，读取失败");
                }
                else
                {
                    SendLog("读取输出线圈", result);

                }
                //将返回的数组转化为字符串的形式
            }
            catch (Exception)
            {

                MessageBox.Show("请检查公共属性是否填写");
            }


        }

        //读取输入线圈
        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                //字段转化
                byte slaveId = (byte)nudSlaveId.Value;
                ushort start = ushort.Parse(tbStart.Text);
                ushort length = (ushort)(nudLength.Value);
                //用数组接收
                byte[] result = modbusrtu.ReadInputCoils(slaveId, start, length);
                if (result == null)
                {
                    MessageBox.Show("连接有问题，请检查后重新查询");
                    //写入日志
                    SendLog("读取输入线圈操作，读取失败");
                }
                else
                {
                    SendLog("读取输入线圈", result);
                }
            }
            catch (Exception)
            {

                MessageBox.Show("请检查公共属性是否填写");
            }



        }

        //03功能码 读取保持寄存器
        private void button3_Click(object sender, EventArgs e)
        {

            try
            {
                //字段转化
                byte slaveId = (byte)nudSlaveId.Value;
                ushort start = ushort.Parse(tbStart.Text);
                ushort length = (ushort)nudLength.Value;
                byte[] result = modbusrtu.ReadOutPutRegisters(slaveId, start, length);
                //判断
                if (result == null)
                {
                    MessageBox.Show("连接出现问题请检查");
                    SendLog("读取保持寄存器，读取失败");

                }
                else
                {
                    SendLog("读取保持寄存器", result);
                }
            }
            catch (Exception)
            {

                MessageBox.Show("请检查公共属性是否填写");
            }


        }
        //读取输入寄存器
        private void button4_Click(object sender, EventArgs e)
        {
            try
            {
                //字段转化
                byte slaveId = (byte)nudSlaveId.Value;
                ushort start = ushort.Parse(tbStart.Text);
                ushort length = (ushort)nudLength.Value;
                byte[] result = modbusrtu.ReadInputRegisters(slaveId, start, length);
                if (result == null)
                {
                    MessageBox.Show("连接出现问题请检查");
                    SendLog("读取输入寄存器，读取失败");

                }
                else
                {
                    SendLog("读取输入寄存器", result);
                }
            }
            catch (Exception)
            {

                MessageBox.Show("请检查公共属性是否填写");
            }


        }
        //写入单线圈
        private void btninput05_Click(object sender, EventArgs e)
        {
            try
            {
                //下拉框里选的是 ON 吗？是就 true，不是就 false” ​，算完存进 value
                bool value = cboCoilValue.Text == "ON";
                byte slaveId = (byte)nudSlaveId.Value;
                ushort start = ushort.Parse(tbStart.Text);
                //05功能码 写入单线圈
                if (modbusrtu.PreSetSingleCoil(slaveId, start, value))
                {
                    //写入日志和报文
                    SendLog("写入单线圈");
                    //展示数据
                    tbReceive.AppendText(cboCoilValue.Text + "\r\n");
                }
                else
                {
                    MessageBox.Show("写入失败，请检查数据");
                    //写入日志
                    SendLog("写入单线圈，写入失败");
                }
            }
            catch (Exception)
            {

                MessageBox.Show("请检查公共属性是否填写");
            }

        }

        //写入单寄存器
        private void btninput06_Click(object sender, EventArgs e)
        {
            try
            {
                //字段转化
                byte slaveId = (byte)nudSlaveId.Value;

                ushort start = ushort.Parse(tbStart.Text);
                ;
                //把int类型的数字，转化成byte类型的数组
                ushort value = ushort.Parse(tbRegisterValue.Text);

                //调用06功能码
                if (modbusrtu.PreSetSingleRegister(slaveId, start, value))
                {
                    //成功后写入数据，日志，报文发送
                    SendLog("写入单寄存器");
                    //写入数据
                    tbReceive.Text = BitConverter.ToString(modbusrtu.UshortToByte(value)).Replace("_", " ");

                }
                else
                {
                    //失败了写入日志
                    MessageBox.Show("连接出现问题");
                    SendLog("写入单寄存器，写入失败");

                }
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.GetType().Name + "：" + ex.Message + "\r\n\r\n" +
         "起始地址 [" + tbStart.Text + "]  字符数 " + tbStart.Text.Length + "\r\n" +
        "寄存器值 [" + tbRegisterValue.Text + "]  字符数 " + tbRegisterValue.Text.Length + "\r\n" +
        "从站地址 " + nudSlaveId.Value);
            }

        }

        //写入多线圈
        private void btnInputMutlCoil_Click(object sender, EventArgs e)
        {

            //转化字段
            byte slaveId = (byte)nudSlaveId.Value;
            ushort start = ushort.Parse(tbStart.Text);
            //把分隔符统一化
            string c = tbCoilsValue.Text.Trim()
                            .Replace(",", " ").Replace("，", " ")
                            .Replace("。", " ").Replace(";", " ")
                            .Replace("\t", " ").Replace("_", " ")
                            .Replace("-", " ");
            //把string 字符串拼接成string 数组
            string[] d = c.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            //创建bool字符串
            bool[] values = new bool[d.Length];

            //循环传递字符串，并且进行条件判断
            for (int i = 0; i < d.Length; i++)
            {
                //创建临时字符串接收数组值
                string f = d[i].Trim().ToUpperInvariant();
                //进行条件判断
                if (f == "ON" || f == "1" || f == "TRUE") values[i] = true;
                else if (f == "OFF" || f == "0" || f == "FALSE") values[i] = false;
                else { MessageBox.Show($"第{ i + 1}项，只能是on/off,1/0,true/false"); };

            }
            //获得values数组  传递数据
            if (modbusrtu.PreSetMultiCoils(slaveId, start, values))
            {
                //传递成功就写入日志，数据和报文
                SendLog("写入多线圈");
                tbReceive.AppendText("写入数据" + c);
            }
            else
            {
                SendLog("写入多线圈操作，写入失败");

            }



        }

        //写入多寄存器
        private void btnInoutMutCoil_Click(object sender, EventArgs e)
        {
            try
            {
                //转化字段
                byte slaveId = (byte)nudSlaveId.Value;
                ushort start = ushort.Parse(tbStart.Text);
                //把用户输入的的分隔符统一
                string c = tbRegistersValue.Text.Trim()
                                    .Replace(",", " ").Replace("，", " ")
                                    .Replace("。", " ").Replace(";", " ")
                                    .Replace("\t", " ").Replace("_", " ")
                                    .Replace("-", " ");

                //把字符串拼接成字符数组,把剩下的空数组删掉
                string[] d = c.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                //让用户输入的内容一个数字占用一个寄存器，也就是两个字节
                byte[] value = new byte[d.Length * 2];

                //循环赋值  把每个字分成高低字节，占用两个字节
                for (int i = 0; i < d.Length; i++)
                {
                    ushort v = ushort.Parse(d[i]);

                    value[i * 2] = (byte)(v >> 8);//取高位
                    value[(i * 2) + 1] = (byte)(v & 0xFF);//取低位

                }

                //调用方法
                if (modbusrtu.PreSetMutiRegister(slaveId, start, value))
                {
                    //写入日志，数据
                    //传递成功就写入日志，数据和报文
                    SendLog("写入多寄存器");
                    tbReceive.AppendText("写入数据" + c);
                }
                else
                {
                    SendLog("写入多寄存器操作，写入失败");
                    return;
                }
            }
            catch (Exception)
            {
                MessageBox.Show("寄存器值必须是 0~65535 的十进制整数，当前输入：" + tbRegistersValue.Text);
                return;
            }




        }
        #endregion
        #region 日志 记录
        //保存日志成txt文件
        private void btn_saveLog_Click(object sender, EventArgs e)
        {
            //新建一个另存为窗口对象
            SaveFileDialog sfd = new SaveFileDialog();
            //文件过滤器
            sfd.Filter = "文本文件(*.txt)|*.txt|所有文件(*.*)|*.*";
            //设置窗体顶部标题名字
            sfd.Title = "保存报文日志";
            //保存文件的时候输入框默认名字
            sfd.FileName = "ModbusRTU_log.txt";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                //把内容全部一次性写入文件
                try
                {
                    File.WriteAllText(sfd.FileName, tbLog.Text);
                    MessageBox.Show("保存成功");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("保存失败：" + ex.Message);
                }
            }
        }
      
        //异常捕获写入日志
        private void LogException(string action, Exception ex)
        {
            //写入发送接收方法
            tbsendAndReceive.AppendText("发送: " +modbusrtu.SendByte +
                                "\r\n返回: " + modbusrtu.ReceiveByte + "\r\n");
            tbLog.AppendText(DateTime.Now + " " + action + " 异常｜" +
                             ex.GetType().Name + "：" + ex.Message + "\r\n");

        }
        private void SendLog(string word,  byte[] result)
        {
            //接收盒子
            string resultByte = BitConverter.ToString(result).Replace("-", " ");
            this.tbReceive.Text = resultByte;
            string SendByte = BitConverter.ToString(modbusrtu.SendByte).Replace("-", " ");
            string ReceiveByte = BitConverter.ToString(modbusrtu.ReceiveByte).Replace("-", " ");
            tbsendAndReceive.AppendText("发送:" + SendByte + "\r\n" + "返回:" + ReceiveByte + "\r\n");
            //同时写入日志
            tbLog.AppendText(DateTime.Now + "进行" + word + "操作,读取成功" + "\r\n");

        }
        //运行成功写入日志
        private void SendLog(string word)
        {

            string SendByte = BitConverter.ToString(modbusrtu.SendByte).Replace("-", " ");
            string ReceiveByte = BitConverter.ToString(modbusrtu.ReceiveByte).Replace("-", " ");
            tbsendAndReceive.AppendText("发送:" + SendByte + "\r\n" + "返回:" + ReceiveByte + "\r\n");
            //同时写入日志
            tbLog.AppendText(DateTime.Now + "进行" + word + "操作,读取成功" + "\r\n");

        }
        
        //清空日志
        private void tbn_cleveLog_Click(object sender, EventArgs e)
        {
            tbLog.Clear();
        }
        #endregion

        #region 无用

        private void groupBox1_Enter(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void label5_Click(object sender, EventArgs e)
        {

        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {

        }
        private void listBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void groupBox3_Enter(object sender, EventArgs e)
        {

        }

        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void ReceiveTimeOutBox_TextChanged(object sender, EventArgs e)
        {

        }
        #endregion
    }
}