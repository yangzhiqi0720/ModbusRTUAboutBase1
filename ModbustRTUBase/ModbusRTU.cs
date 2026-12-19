using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ModbustRTUBase
{
    public class ModbusRTU
    {
        #region 创建串口对象
        private SerialPort serialport;

        #endregion
        #region 构造方法
        public ModbusRTU()
        {
            //创建一个串口对象，在这里创建不用额外调用，一开始创建对象的时候就会直接创建对象
            serialport = new SerialPort();
        }

        #endregion

        #region 字段，四个超时属性  写入 读取 接收 循环接收时等待的时间  发送接收完整报文的数组
        //读取超时
        public int ReadTimeOut { get; set; } = 2000;

        //写入超时
        public int WriteTimeOut { get; set; } = 2000;

        //每次循环超时时间
        public int SleepTime { get; set; } = 25;

        //接收超时
        public int ReceiveTimeOut { get; set; } = 5000;

        //发送
        public byte[] SendByte { get; private set; }

        //返回
        public byte[] ReceiveByte { get; private set; }

        //错误检测字段
        public string ErroReceive { get; private set; } = " ";
        #endregion


        #region 打开关闭连接  
        /// <summary>
        /// 打开串口连接
        /// </summary>
        /// <param name="portName">串口号</param>
        /// <param name="baudRate">波特率</param>
        /// <param name="parity">校验位</param>
        /// <param name="dataBits">数据位</param>
        /// <param name="stopBits">停止位</param>
        /// <returns>成功true 失败false</returns>
        public bool Connect(string portName, int baudRate = 9600,
            Parity parity = Parity.None, int dataBits = 8, StopBits stopBits = StopBits.One)
        {
            try
            {
                ErroReceive = "";
                //判断串口连接是否已经打开
                if (serialport != null && serialport.IsOpen) return false;
                //将局部变量赋值给serialport
                serialport.PortName = portName;
                serialport.BaudRate = baudRate;
                serialport.DataBits = dataBits;
                serialport.Parity = parity;
                serialport.StopBits = stopBits;

                //设置串口超时 读写
                serialport.WriteTimeout = this.WriteTimeOut;
                serialport.ReadTimeout = this.ReadTimeOut;


                //打开串口 这里容易出错try-catch接收一下  防止程序直接崩溃
                serialport.Open();
                return true;

            }
            catch (UnauthorizedAccessException ex) {
                //把错误数据传给字段erroReceive  并返回false
                ErroReceive = ex.Message;
                return false;
            }// 串口被占用
            catch (IOException ex)
            {
                ErroReceive = ex.Message;
                return false;
            }// 口不存在、驱动异常
            catch (ArgumentException ex) {
                ErroReceive = ex.Message;
                return false;
            } // 端口名非法
            catch (InvalidOperationException ex) {
                ErroReceive = ex.Message;
                return false;
            }// 串口已打开/状态不对
             // 兜底
            catch (Exception ex)
            {
                ErroReceive = ex.Message;
                return false;
            }

        }

        //关闭连接
        public void DisConnect()
        {
            try
            {
                ErroReceive = "";
                if (serialport != null && serialport.IsOpen) serialport.Close();
            }
            catch (IOException) { }
            catch (Exception ex)
            {

                ErroReceive = ex.Message;
            }
           
            
        }
        #endregion

        #region 发送接收方法
        /// <summary>
        /// 发送一帧，接受一帧
        /// </summary>
        /// <param name="send">要发送的完整报文</param>
        /// <param name="receive">输出参数，收到的完整相应</param>
        /// <returns></returns>
        private bool SendAndReceive(byte[] send, ref byte[] receive)
        {
            ErroReceive = "";
            //清空输出参数，避免调用方法拿到上一次接收的残留的数据
            receive = null;


            //把要发送的完整报文传给sendByte

            SendByte = send;
            //清空上次接收的数组
            ReceiveByte = null;


            try
            {
                //清理两个缓冲区
                //上次超时的响应可能还放在缓冲区
                this.serialport.DiscardInBuffer();
                this.serialport.DiscardOutBuffer();

                //把整段帧发出去
                serialport.Write(send, 0, send.Length);

                //准备每次读取装报文的容器
                byte[] buffer = new byte[1024];

                //用memorystream当仓库
                MemoryStream memoryStream = new MemoryStream();


                //设置时间来计算超时时间
                DateTime start = DateTime.Now;

                while (true)
                {
                    //设置线程休眠时间 10毫秒
                    Thread.Sleep(SleepTime);
                    //判断数据是否传输完毕   如果>0则是没传输完毕


                    if (serialport.BytesToRead > 0)
                    {

                        //把串口中的东西读出来  返回字节数，并且把数据
                        int count = serialport.Read(buffer, 0, buffer.Length);

                        //把读出来的数据加入到stream中
                        memoryStream.Write(buffer, 0, count);
                    }
                    //如果没有数据了
                    else
                    {
                        if (memoryStream.Length > 0) break;
                        //判断是否超时
                        if ((DateTime.Now - start).TotalMilliseconds > ReceiveTimeOut) return false;
                    }
                }

                //把memorystream变成数组交给调用者
                receive = memoryStream.ToArray();
                ReceiveByte = receive;
                return true;
            }
            catch (IOException ex) {
                ErroReceive = ex.Message;
                return false;
            }           // 设备断开、写超时
            catch (InvalidOperationException ex) {
                ErroReceive = ex.Message;
                return false;
            } // 串口没打开
            catch (TimeoutException ex) {
                ErroReceive = ex.Message;
                return false;
            }         // 读超时（取决于 ReadTimeout 行为）
            catch (Exception ex) {
                ErroReceive = ex.Message;
                return false;
            }

        }
        #endregion

        #region 03功能码 保持寄存器
        /// <summary>
        /// 功能码03：可读可写16位寄存器,
        /// </summary>
        /// <param name="slaveId">从站地址</param>
        /// <param name="start">起始寄存器地址</param>
        /// <param name="length">读几个寄存器</param>
        /// <returns></returns>
        public byte[] ReadOutPutRegisters(byte slaveId, ushort start, ushort length)
        {
            //数量为0直接返回
            if (length == 0) return null;
            //拼接报文
            List<byte> sendCommand = new List<byte>();
            sendCommand.Add(slaveId);
            //拼接功能码
            sendCommand.Add(0x03);
            //拼接起始地址
            sendCommand.Add((byte)(start / 256));//起始地址的高字节
            sendCommand.Add((byte)(start % 256));//起始地址低字节
            //拼接数量
            sendCommand.Add((byte)(length / 256));
            sendCommand.Add((byte)(length % 256));
            //拼接CRC
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));

            //发送接收报文
            byte[] receive = null;

            //数据区字节数  = 寄存器个数x2
            int byteLength = length * 2;

            //发送报文，并且判断是否发送成功
            if (SendAndReceive(sendCommand.ToArray(), ref receive))
            {
                //发送成功后,校验报文  CRC检查，长度检查
                if (CheckCRC(receive) && receive.Length == 5 + byteLength)
                {
                    if (receive[0] == slaveId && receive[1] == 0x03 && receive[2] == byteLength)
                    {
                        //第五步:解析-->把返回的数据内容赋值给result
                        byte[] result = new byte[byteLength];
                        Array.Copy(receive, 3, result, 0, byteLength);
                        return result;

                    }
                }
            }
            return null;
        }

        #endregion

        #region 04功能码 读取输入寄存器
        /// <summary>
        /// 04功能码，读取输入寄存器
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">起始地址</param>
        /// <param name="length">读取长度</param>
        /// <returns></returns>
        public byte[] ReadInputRegisters(byte slaveId, ushort start, ushort length)
        {
            if (length == 0) return null;
            //拼接报文
            List<byte> sendCommand = new List<byte>();

            sendCommand.Add(slaveId);
            sendCommand.Add(0x04);
            sendCommand.Add((byte)(start >> 8));//取高字节
            sendCommand.Add((byte)(start & 0xFF));//取低字节
            sendCommand.Add((byte)(length >> 8));
            sendCommand.Add((byte)(length & 0xFF));

            //添加CRC校验
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));

            //发送接收报文
            byte[] receive = null;
            int byteLength = length * 2;

            //判断是否发送成功  成功后进行校验
            if (SendAndReceive(sendCommand.ToArray(), ref receive))
            {
                //成功后进行校验，CRC长度 字节位置
                if (CheckCRC(receive) && receive.Length == 5 + byteLength)
                {
                    if (receive[0] == slaveId && receive[1] == 0x04 && receive[2] == byteLength)
                    {
                        //全部判断成功后把数据内容返回给调用者
                        byte[] result = new byte[byteLength];
                        Array.Copy(receive, 3, result, 0, byteLength);
                        return result;
                    }
                }
            }
            return null;
        }
        #endregion

        #region 05功能码 预置(写入)单线圈
        /// <summary>
        /// 写入单线圈
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">起始地址</param>
        /// <param name="value">线圈的值</param>
        /// <returns></returns>
        public bool PreSetSingleCoil(byte slaveId, ushort start, bool value)
        {
            //拼接报文
            List<byte> sendCommand = new List<byte>();

            sendCommand.Add(slaveId);
            sendCommand.Add(0x05);
            sendCommand.Add((byte)(start >> 8));//读取高字节
            sendCommand.Add((byte)(start & 0xFF));//读取低字节

            //对值进行判断，只能有两种ON = 0xFF00，OFF = 0x0000  两个低字节都是0x00 高字节分别为0xff 0x00
            sendCommand.Add(value ? (byte)0xFF : (byte)0x00);//值的高字节
            sendCommand.Add(0x00);//低字节恒为零

            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));

            //发送接收
            byte[] receive = null;
            if (SendAndReceive(sendCommand.ToArray(), ref receive))
            {
                //进行校验
                // 05 的正常响应 是请求响应报文完全一样
                if (CheckCRC(receive) && receive.Length == 8)
                {
                    //根据报文原理，让两个数组逐字节比对
                    return ByteArrayBool(receive, sendCommand.ToArray(), receive.Length);
                }
            }
            return false;

        }
        #endregion

        #region 06功能码 写入单寄存器
        /// <summary>
        /// 写入单寄存器  要重载
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">开始地址</param>
        /// <param name="value">写入的值</param>
        /// <returns></returns>
        public bool PreSetSingleRegister(byte slaveId, ushort start, byte[] value)
        {
            //因为一个寄存器占两个字节，所以写入的值必须是 2字节，也就是 vlaue。length==2
            if (value == null || value.Length != 2) return false;
            //拼接报文
            List<byte> sendCommand = new List<byte>();

            sendCommand.Add(slaveId);
            sendCommand.Add(0x06);

            sendCommand.Add((byte)(start >> 8));
            sendCommand.Add((byte)(start & 0xFF));

            //这里的value已经是2字节了 直接添加到sendcommand里面就行
            sendCommand.AddRange(value);

            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));

            //发送接收报文
            byte[] receive = null;
            if (SendAndReceive(sendCommand.ToArray(), ref receive))
            {
                    
                //06功能码发送跟返回报文跟05功能码一样
                if (CheckCRC(receive)&&receive != null && receive.Length == 8)
                {
                    //两个数组比较
                    return ByteArrayBool(receive, sendCommand.ToArray(), receive.Length);
                }

            }
            return false;

        }


        //因为调用者的可能是ushort或者short类型的值，这个时候我们要进行重载
        public bool PreSetSingleRegister(byte slaveId, ushort start, short value)
        {
            byte[] values = new byte[2];
            values[0] = (byte)(value >> 8);
            values[1] = (byte)(value & 0xFF);
            return PreSetSingleRegister(slaveId, start, values);
        }
        public bool PreSetSingleRegister(byte slaveId, ushort start, ushort value)
        {
            byte[] values = new byte[2];
            values[0] = (byte)(value >> 8);
            values[1] = (byte)(value & 0xFF);
            return PreSetSingleRegister(slaveId, start, values);
        }
        #endregion

        #region 0F功能码 写入(预置)多线圈
        /// <summary>
        /// 写入多线圈
        // [0] 站号
        //[1] 功能码 0F
        //[2][3] 起始地址
        //[4][5] 线圈数量
        //[6]    字节数  ← 注意！是"数据有几个字节"，不是线圈个数
        //[7..] 数据    ← N 个字节
        //[末2]  CRC
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">起始地址</param>
        /// <param name="values">写入值</param>
        /// <returns>是否插入成功</returns>
        public bool PreSetMultiCoils(byte slaveId, ushort start, bool[] values)
        {
            //判断写入数据是否为空
            if (values == null || values.Length == 0) return false;

            //第一步 先把bool类型数组 打包成byte数组
            byte[] setArray = GetByteArrayFromBoolArray(values);

            //拼接报文
            List<byte> sendCommand = new List<byte>();
            sendCommand.Add(slaveId);
            sendCommand.Add(0x0F);

            sendCommand.Add((byte)(start >> 8));
            sendCommand.Add((byte)(start & 0xFF));

            sendCommand.Add((byte)(values.Length >> 8));
            sendCommand.Add((byte)(values.Length & 0xFF));
            //字节数
            sendCommand.Add((byte)setArray.Length);
            //数据区
            sendCommand.AddRange(setArray);
            //CRC校验 长度9+数据区（N）
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));

            //发送接收  同时进行判断
            byte[] receive = null;
            if (SendAndReceive(sendCommand.ToArray(), ref receive))
            {
                //CRCcheck 以及长度和名字检查
                if (CheckCRC(receive) && receive.Length == 8)
                {
                    //发送接收报文前六位字节完全一样
                    return ByteArrayBool(receive, sendCommand.ToArray(), 6);
                }
            }
            return false;

        }
        #endregion

        #region 10功能码 写入多寄存器
        /// <summary>
        /// 一个寄存器两个字节 所以values必定为偶数
        /// </summary>
        /// <param name="slaveId"></param>
        /// <param name="start"></param>
        /// <param name="values"></param>
        /// <returns></returns>
        public bool PreSetMutiRegister(byte slaveId, ushort start, byte[] values)
        {
            //对vlaues进行判断
            if (values == null || values.Length == 0 || values.Length % 2 == 1) return false;
            //寄存器个数
            int RegisterLength = values.Length / 2;

            //拼接报文
            List<byte> sendCommand = new List<byte>();

            sendCommand.Add(slaveId);
            sendCommand.Add(0x10);
            sendCommand.Add((byte)(start >> 8));
            sendCommand.Add((byte)(start & 0xFF));
            sendCommand.Add((byte)(RegisterLength >> 8));
            sendCommand.Add((byte)(RegisterLength & 0xFF));

            //字节数
            sendCommand.Add((byte)values.Length);
            //数据
            sendCommand.AddRange(values);

            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));

            //发送接收报文
            byte[] receive = null;
            if (SendAndReceive(sendCommand.ToArray(), ref receive))
            {
                //校验判断
                if (CheckCRC(receive) && receive.Length == 8)
                {
                    return ByteArrayBool(receive, sendCommand.ToArray(), 6);
                }
            }

            return false;

        }
        #endregion

        #region 01功能码 读取输出线圈
        /// <summary>
        /// 读取输出线圈  一个线圈占一个位   1/8个字节
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">起始线圈地址</param>
        /// <param name="length">读取线圈个数</param>
        /// <returns></returns>
        public byte[] ReadOutputCoils(byte slaveId, ushort start, ushort length)
        {
            //判断长度不能为0
            if (length == 0) return null;
            //拼接报文
            List<byte> sendCommand = new List<byte>();

            sendCommand.Add(slaveId);
            sendCommand.Add(0x01);
            sendCommand.Add((byte)(start >> 8));
            sendCommand.Add((byte)(start & 0xFF));
            sendCommand.Add((byte)(length >> 8));
            sendCommand.Add((byte)(length & 0xFF));

            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));

            //发送接收报文
            byte[] receive = null;

            int byteLength = length % 8 == 0 ? length / 8 : length / 8 + 1;

            if (SendAndReceive(sendCommand.ToArray(), ref receive))
            {
                //校验
                if (CheckCRC(receive) && receive.Length == 5 + byteLength)
                {
                    if (receive[0] == slaveId && receive[1] == 0x01 && receive[2] == byteLength)
                    {
                        //解析：把查到的数据原样拷贝打包出去  
                        byte[] result = new byte[byteLength];
                        Array.Copy(receive, 3, result, 0, byteLength);

                        return result;
                    }
                }
            }

            return null;


        }
        #endregion

        #region 02功能码 读取输入线圈
        public byte[] ReadInputCoils(byte slaveId, ushort start, ushort length)
        {
            //读取长度不能位01
            if (length == 0) return null;
            //拼接报文
            List<byte> sendCommand = new List<byte>();

            sendCommand.Add(slaveId);
            sendCommand.Add(0x02);
            sendCommand.Add((byte)(start >> 8));
            sendCommand.Add((byte)(start & 0xFF));

            sendCommand.Add((byte)(length >> 8));
            sendCommand.Add((byte)(length & 0xFF));
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));

            //发送接收报文
            byte[] receive = null;
            int byteLength = length % 8 == 0 ? length / 8 : length / 8 + 1;

            if (SendAndReceive(sendCommand.ToArray(), ref receive))
            {
                if (CheckCRC(receive) && receive.Length == 5 + byteLength)
                {
                    if (receive[0] == slaveId && receive[1] == 0x02 && receive[2] == byteLength)
                    {
                        //解析,把读取到的线圈赋值给新数组
                        byte[] result = new byte[byteLength];
                        Array.Copy(receive, 3, result, 0, byteLength);
                        return result;
                    }
                }
            }
            return null;
        }
        #endregion

        #region CRC校验
        //高低字节表
        private static readonly byte[] aucCRCHi =
        {
        0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
        0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
        0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
        0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
        0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
        0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
        0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
        0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
        0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
        0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
        0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
        0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
        0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
        0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
        0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
        0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40
        };

        // CRC 低字节表（256 项）
        private static readonly byte[] aucCRCLo =
        {
        0x00, 0xC0, 0xC1, 0x01, 0xC3, 0x03, 0x02, 0xC2, 0xC6, 0x06, 0x07, 0xC7, 0x05, 0xC5, 0xC4, 0x04,
        0xCC, 0x0C, 0x0D, 0xCD, 0x0F, 0xCF, 0xCE, 0x0E, 0x0A, 0xCA, 0xCB, 0x0B, 0xC9, 0x09, 0x08, 0xC8,
        0xD8, 0x18, 0x19, 0xD9, 0x1B, 0xDB, 0xDA, 0x1A, 0x1E, 0xDE, 0xDF, 0x1F, 0xDD, 0x1D, 0x1C, 0xDC,
        0x14, 0xD4, 0xD5, 0x15, 0xD7, 0x17, 0x16, 0xD6, 0xD2, 0x12, 0x13, 0xD3, 0x11, 0xD1, 0xD0, 0x10,
        0xF0, 0x30, 0x31, 0xF1, 0x33, 0xF3, 0xF2, 0x32, 0x36, 0xF6, 0xF7, 0x37, 0xF5, 0x35, 0x34, 0xF4,
        0x3C, 0xFC, 0xFD, 0x3D, 0xFF, 0x3F, 0x3E, 0xFE, 0xFA, 0x3A, 0x3B, 0xFB, 0x39, 0xF9, 0xF8, 0x38,
        0x28, 0xE8, 0xE9, 0x29, 0xEB, 0x2B, 0x2A, 0xEA, 0xEE, 0x2E, 0x2F, 0xEF, 0x2D, 0xED, 0xEC, 0x2C,
        0xE4, 0x24, 0x25, 0xE5, 0x27, 0xE7, 0xE6, 0x26, 0x22, 0xE2, 0xE3, 0x23, 0xE1, 0x21, 0x20, 0xE0,
        0xA0, 0x60, 0x61, 0xA1, 0x63, 0xA3, 0xA2, 0x62, 0x66, 0xA6, 0xA7, 0x67, 0xA5, 0x65, 0x64, 0xA4,
        0x6C, 0xAC, 0xAD, 0x6D, 0xAF, 0x6F, 0x6E, 0xAE, 0xAA, 0x6A, 0x6B, 0xAB, 0x69, 0xA9, 0xA8, 0x68,
        0x78, 0xB8, 0xB9, 0x79, 0xBB, 0x7B, 0x7A, 0xBA, 0xBE, 0x7E, 0x7F, 0xBF, 0x7D, 0xBD, 0xBC, 0x7C,
        0xB4, 0x74, 0x75, 0xB5, 0x77, 0xB7, 0xB6, 0x76, 0x72, 0xB2, 0xB3, 0x73, 0xB1, 0x71, 0x70, 0xB0,
        0x50, 0x90, 0x91, 0x51, 0x93, 0x53, 0x52, 0x92, 0x96, 0x56, 0x57, 0x97, 0x55, 0x95, 0x94, 0x54,
        0x9C, 0x5C, 0x5D, 0x9D, 0x5F, 0x9F, 0x9E, 0x5E, 0x5A, 0x9A, 0x9B, 0x5B, 0x99, 0x59, 0x58, 0x98,
        0x88, 0x48, 0x49, 0x89, 0x4B, 0x8B, 0x8A, 0x4A, 0x4E, 0x8E, 0x8F, 0x4F, 0x8D, 0x4D, 0x4C, 0x8C,
        0x44, 0x84, 0x85, 0x45, 0x87, 0x47, 0x46, 0x86, 0x82, 0x42, 0x43, 0x83, 0x41, 0x81, 0x80, 0x40
        };

        /// <summary>
        /// 计算 CRC16-MODBUS。
        /// </summary>
        /// <param name="pucFrame">要计算的字节数组</param>
        /// <param name="usLen">算前几个字节</param>
        /// <returns>2 字节：[0] = 低字节，[1] = 高字节（正好是线上顺序）</returns>
        public static byte[] CRC16(byte[] pucFrame, int usLen)
        {
            // pucFrame 的下标，从头开始取字节  从第几个开始校验 
            int i = 0;

            // 【作用】结果寄存器，初值 0xFFFF（Modbus 规范规定，不能写成 0）
            // 【注意】res[0] 参与运算时扮演"高字节寄存器"的角色，
            //        但最终它的值是"低字节"。名字和含义不一致是这段经典代码的历史遗留，
            //        你只要记住结论：res[0]=低字节、res[1]=高字节。
            byte[] res = new byte[2] { 0xFF, 0xFF };

            // 查表用的索引，范围 0~255（正好是 1 个字节的可能值）
            ushort iIndex;

            // 【写法解释】usLen-- > 0：先判断 usLen 是否大于 0，再把 usLen 减 1。
            //            循环体会执行 usLen 次，正好处理 usLen 个字节。
            while (usLen-- > 0)
            {
                // ① 用当前结果和当前字节异或，得到一个 0~255 的索引
                //    i++：先取 pucFrame[i]，再把 i 加 1
                iIndex = (ushort)(res[0] ^ pucFrame[i++]);

                // ② 查"高字节表"，和 res[1] 异或，得到新的 res[0]
                res[0] = (byte)(res[1] ^ aucCRCHi[iIndex]);

                // ③ 查"低字节表"，直接得到新的 res[1]
                res[1] = aucCRCLo[iIndex];
            }

            // 【作用】返回 2 字节，调用方直接 AddRange 追加到报文末尾即可
            return res;
        }

        /// <summary>
        /// 校验一个"完整帧"（末尾已经带了 2 字节 CRC）是否正确。
        /// </summary>
        /// <param name="value">完整帧，例如 01 03 04 00 64 00 0A 3B EB</param>
        /// <returns>true = CRC 正确</returns>
        public static bool CheckCRC(byte[] value)
        {
            // 空数组没法校验
            if (value == null) return false;

            // 最短的合法帧也得有 4 字节：站号(1) + 功能码(1) + CRC(2)
            if (value.Length < 4) return false;

            // 帧总长度
            int length = value.Length;

            // 【作用】把最后 2 个字节（CRC）去掉，剩下的重新算一遍
            byte[] buf = new byte[length - 2];
            Array.Copy(value, 0, buf, 0, buf.Length);

            // 重新计算 CRC
            byte[] crc = CRC16(buf, buf.Length);

            // 【比较】算出来的 [0] 应该等于帧的倒数第 2 字节（低字节）
            //         [1] 应该等于最后一个字节（高字节）
            return crc[0] == value[length - 2] && crc[1] == value[length - 1];
        }

        /// <summary>
        /// 给一帧追加 2 字节 CRC，返回新数组。
        /// 【说明】本类里没用到（各方法都是自己 AddRange），留着当工具方法。
        /// </summary>
        public static byte[] AppendCrc(byte[] frame)
        {
            // 新数组比原来长 2
            byte[] result = new byte[frame.Length + 2];

            // 先把原内容拷过去
            Array.Copy(frame, 0, result, 0, frame.Length);

            // 算 CRC
            byte[] crc = CRC16(frame, frame.Length);

            // 低字节在前、高字节在后（Modbus 规定）
            result[frame.Length] = crc[0];
            result[frame.Length + 1] = crc[1];

            return result;
        }
        #endregion

        #region 数组比较
        private bool ByteArrayBool(byte[] b1, byte[] b2, int lengths)
        {
            //有一个为空就不会相等
            if (b1 == null || b2 == null) return false;

            //只比较前 lengths 个字节，且不超过两个数组各自的长度
            //原来要求两数组等长：0F/10 请求是 9+N 字节、响应固定 8 字节，导致永远比对失败
            int n = Math.Min(Math.Min(b1.Length, b2.Length), lengths);

            //逐字节判断
            for (int i = 0; i < n; i++)
            {
                if (b1[i] != b2[i]) return false;
            }
            return true;
        }
        #endregion

        #region 位打包 bool[]->byte[]
        /// <summary>
        /// 把bool类型的数组里面的true和false 根据0 /1插入到byte类型的数组里面0000 0000  
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        private byte[] GetByteArrayFromBoolArray(bool[] value)
        {
            //对value.length进行判断   如果是8的倍数就直接写     不是就是整数+1
            int byteLength = value.Length % 8 == 0 ? value.Length / 8 : value.Length / 8 + 1;
            //创建结果数组        byteLength表示需要多少个字节才能装满这些线圈  也就是value中的值
            byte[] result = new byte[byteLength];
            //依靠循环，一个字节一个字节的穿值
            for (int i = 0; i < result.Length; i++)
            {
                //因为每个字节线圈可能没装满，所以这里就要去判断 每个字节里面要判断 多少位
                //eg:value.length==9那么第一次循环total=8  第二次total=1
                int total = Math.Min(8, value.Length - 8 * i);

                //逐位去填
                for (int j = 0; j < total; j++)
                {
                    result[i] = SetBitValue(result[i], j, value[8 * i + j]);
                }
            }

            return result;

        }

        //逐位填写
        /// <summary>
        /// 逐位去填写值 1==true  0== false
        /// </summary>
        /// <param name="src">原字节</param>
        /// <param name="bit">修改第几位</param>
        /// <param name="value">修改的值</param>
        /// <returns></returns>
        private byte SetBitValue(byte src, int bit, bool value)
        {
            //创建一个地Bit位是1的掩码，为了修改第bit位为0/1

            byte mask = (byte)(1 << bit);
            //修改值
            //src | mask  --->true  把bit位变成1
            //src & ~mask  --->false  把bit位变成0
            return value ? (byte)(src | mask) : (byte)(src & ~mask);
        }
        #endregion

        #region int->byte[] 32位 转化为4字节 
        public byte[] IntToByte(int value)
        {
            byte b0 = (byte)((value>>24) & 0xFF);//最高位
            byte b1 = (byte)((value >> 16) & 0xFF);
            byte b2 = (byte)((value >> 8) & 0xFF);
            byte b3 = (byte)(value & 0xFF);
            byte[] result = { b0, b1, b2, b3 };
            return result;
        }
        #endregion
        #region ushort->byte[] 16转化成2位
        public byte[] UshortToByte(ushort value)
        {
            byte high = (byte)((value >> 8) & 0xFF); // 高 8 位
            byte low = (byte)(value & 0xFF);        // 低 8 位
            return new byte[] { high, low };
        }
        #endregion
    }
}
