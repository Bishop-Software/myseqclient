using System;

using SpeechLib;

using System.IO;

using System.Drawing;

using System.Threading;

using System.Threading.Tasks;

using System.Collections;

using System.Diagnostics;

using System.Windows.Forms;

using System.ComponentModel;

using System.Text.RegularExpressions;

using System.Runtime.InteropServices;



// Class Files

using SocketSystem;

using Structures;



namespace myseq 

{   

    public enum RequestType 

    {

        //Bit Flags determining what data to send to the client

        ZONE = 0x00000001,

        PLAYER = 0x00000002,

        TARGET = 0x00000004,

        MOBS = 0x00000008,

        GROUND_ITEMS = 0x00000010,

        GET_PROCESSINFO = 0x00000020,

        SET_PROCESSINFO = 0x00000040,

        WORLD = 0x00000080,

        /// <summary>The server only answers this when it is sent on its own.</summary>
        PROTOCOL_VERSION = 0x00000100

    }



    public class EQCommunications

    {

        /// <summary>
        /// The version of the record format that this client reads. The server's docs/protocol.md
        /// describes it: https://github.com/Bishop-Software/myseqserver/blob/develop/docs/protocol.md
        /// </summary>
        public const uint ProtocolVersion = 1;

        // Variables to store any incomplete packets till the next chunk arrives.

        public int incompleteCount = 0;

        public bool RequestPending = false;

        public CSocketClient pSocketClient = null;

        private bool update_hidden = false;

        private bool mbGetProcessInfo = false;

        public int newProcessID = 0;

        bool send_process = false;

        public int numPackets = 0; // Total Packets expected

        public int numProcessed = 0; // No. of Packets already processed        

        public byte   []incompletebuffer = new byte[2048];

        

        private EQData eq;

        private frmMain f1; // TODO: get rid of this

        private readonly Control window;

        /// <summary>
        /// The socket calls back on its own threads. Everything it changes is also used to draw
        /// the map and lists, so run it on the window's thread, one step at a time. This waits
        /// until it is done, because the socket reuses its buffer for the next read.
        /// </summary>
        private void RunOnWindowThread(CSocketClient pSocket, Action action)
        {
            if (!window.IsHandleCreated)
                return;

            try
            {
                window.Invoke((Action)(() =>
                {
                    // Ignore a connection that was closed or replaced while this was waiting.
                    if (pSocket == pSocketClient)
                        action();
                }));
            }
            // The window closed while this was waiting, so nothing needs the data any more.
            catch (Exception) when (window.Disposing || window.IsDisposed || !window.IsHandleCreated) { }
        }

        public void UpdateHidden()
        {
            update_hidden = true;
        }

        public EQCommunications(EQData eq,frmMain f1,Control window = null)

        {

            this.eq = eq;

            this.f1 = f1;

            this.window = window ?? f1;

        }

        

        public void StopListening() 

        {

            try 

            {

                RequestPending = false;

                numPackets = numProcessed = 0;
                newProcessID = 0;
                send_process = false;



                if (pSocketClient != null)

                    pSocketClient.Dispose();



                pSocketClient = null;

            }

            catch (Exception pException) {LogLib.WriteLine("Error with StopListening(): " + pException.Message);}

        }

        /// <summary>
        /// Connects without holding up the window. Calls <paramref name="done"/> on the window's thread
        /// with null, or with the reason it failed. StopListening cancels it, and then it is not called.
        /// </summary>
        public void ConnectToServer(string address, int port, Action<string> done)
        {
            // Also forgets a character that was chosen before, which may not run on this server
            StopListening();

            var socket = new CSocketClient(100000, null, MessageHandlerClient, CloseHandler, ErrorHandler);
            pSocketClient = socket;
            mbGetProcessInfo = true;

            // Not RunOnWindowThread, because connecting on startup can finish before the window exists
            var windowThread = new WindowsFormsSynchronizationContext();

            Task.Run(() =>
            {
                string error = null;
                try { socket.Connect(address, port); }
                catch (Exception ex) { error = ex.Message; }

                windowThread.Post(state => FinishConnecting(socket, error, done), null);
            });
        }

        private void FinishConnecting(CSocketClient socket, string error, Action<string> done)
        {
            if (socket != pSocketClient)
            {
                socket.Dispose(); // cancelled, but the server may have answered after that
                return;
            }

            if (error == null)
            {
                try
                {
                    socket.Receive();

                    // Tick waits for the reply before it asks for anything else. Servers up to
                    // 3.1.0 reply without a version, and use version 1.
                    RequestPending = true;
                    SendData(BitConverter.GetBytes((int)RequestType.PROTOCOL_VERSION));
                }
                catch (Exception ex) { error = ex.Message; }
            }

            if (error != null)
            {
                error = "Could not connect to the server: " + error;
                LogLib.WriteLine(error);
                StopListening();
            }

            done(error);
        }

        /// <summary>Disconnects from a server with another record format, and says what to update.</summary>
        private void CheckVersion(uint version)
        {
            if (version == ProtocolVersion)
                return;

            bool newer = version > ProtocolVersion;
            string message = "This server is " + (newer ? "newer" : "older") + " than your client, and they do not work together.\r\n\r\nUpdate the "
                + (newer ? "client" : "server") + ": https://github.com/Bishop-Software/" + (newer ? "myseqclient" : "myseqserver") + "/releases";
            LogLib.WriteLine("The server uses protocol version " + version + " and this client uses " + ProtocolVersion + ".");

            // Not now, because the socket still reads on after this reply
            CSocketClient socket = pSocketClient;
            window.BeginInvoke((Action)(() =>
            {
                if (socket != pSocketClient)
                    return;

                f1.StopListening();
                MessageBox.Show(f1, message, "Server Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }));
        }



        //********************************************************************

        /// <summary> Called when a message is extracted from the socket </summary>

        /// <param name="pSocket"> The SocketClient object the message came from </param>

        /// <param name="iNumberOfBytes"> The number of bytes in the RawBuffer inside the SocketClient </param>

        public void MessageHandlerClient(CSocketClient pSocket, Int32 iNumberOfBytes) 

        {

            // Process the packet

            try {RunOnWindowThread(pSocket, () => ProcessPacket(pSocket.GetRawBuffer, iNumberOfBytes));}

            catch (Exception pException) {LogLib.WriteLine("Error with ProcessPacket: " + pException.Message);}

        }



        //********************************************************************

        /// <summary> Called when a socket connection is closed </summary>

        /// <param name="pSocket"> The SocketClient object the message came from </param>

        public void CloseHandler(CSocketClient pSocket) 

        {

            try {
                RunOnWindowThread(pSocket, () =>
                {
                    if (f1 != null)
                        f1.StopListening();
                    else
                        StopListening();
                });
            }

            catch (Exception pException) {LogLib.WriteLine("Error with CloseHandler(): " + pException.Message);}

        }

        //********************************************************************

        /// <summary> Called when a socket error occurs </summary>

        /// <param name="pSocket"> The SocketClient object the message came from </param>

        /// <param name="pException"> The reason for the error </param>

        public void ErrorHandler(CSocketClient pSocket, Exception pException) 

        {

            LogLib.WriteLine("Error with ErrorHandler(): " + pException.Message);

            MessageBox.Show (pException.Message);

        }



        private void SendData(byte[] data) 

        {

            pSocketClient.Send(data);

        }           

        

        public void Tick()        

        {

            int Request;

            

            try 

            {

                if (!RequestPending) 

                {

                    

                    if (newProcessID > 0 && !mbGetProcessInfo)
                    {
                        if (send_process == false)
                        {
                            // We have a request to change the process
                            //byte[] requestdata = new byte[8];

                            //byte[] request = BitConverter.GetBytes((int)(RequestType.SET_PROCESSINFO ));
                            Request = (int)(RequestType.SET_PROCESSINFO);
                            //Array.Copy(request, 0, requestdata, 0, 4);

                            //byte[] proc = BitConverter.GetBytes((uint) newProcessID);

                            //Array.Copy(proc, 0, requestdata, 4, 4);
                            SendData(BitConverter.GetBytes(Request));
                            send_process = true;
                        }
                        else
                        {
                            SendData(BitConverter.GetBytes(newProcessID));
                            send_process = false;
                            //SendData(requestdata);

                            newProcessID = 0;

                            mbGetProcessInfo = true;
                        }
                    }
                    else
                    {
                        RequestPending = true;
                        Request = (int)(RequestType.ZONE | RequestType.PLAYER | RequestType.TARGET | RequestType.MOBS | RequestType.GROUND_ITEMS | RequestType.WORLD);



                        if (mbGetProcessInfo && newProcessID == 0)
                        {

                            mbGetProcessInfo = false;

                            Request = Request | (int)RequestType.GET_PROCESSINFO;

                        }



                        SendData(BitConverter.GetBytes(Request));
                    }

                }

            }

            catch (Exception ex) {LogLib.WriteLine("Error in timPackets_Tick: ", ex);}

            

        }

        

        public void CharRefresh()

        {

            if (pSocketClient != null) 

            {

                //if (RequestPending) 

                //{

                    mbGetProcessInfo = true;

                //}

                //else

                //{

                //    RequestPending = true;

                //    int request = (int)RequestType.GET_PROCESSINFO;

                //    SendData(BitConverter.GetBytes(request));

                //}        

            }

        }



        public void SwitchCharacter(ProcessInfo PI)

        {
            
            if (PI != null && PI.ProcessID > 0)
                newProcessID = PI.ProcessID;

            //byte[] requestdata = new byte[8];

            //byte[] request = BitConverter.GetBytes((int)(RequestType.SET_PROCESSINFO | RequestType.ZONE | RequestType.PLAYER | RequestType.TARGET | RequestType.MOBS | RequestType.GROUND_ITEMS | RequestType.WORLD));

            //Array.Copy(request, 0, requestdata, 0, 4);



            //byte[] proc = BitConverter.GetBytes(PI.ProcessID);

            //Array.Copy(proc, 0, requestdata, 4, 4);

            //SendData(requestdata);

        }

        public bool CanSwitchChars()
        {
            return ((newProcessID == 0) && (mbGetProcessInfo == false));
        }

        public void ProcessPacket(byte[] packet, int bytes) 

        {

            int offset = 0;

            const int SIZE_OF_PACKET = 100;

            try {

                if (bytes > 0) 

                {

                    // we have received some bytes, check if this is the beginning of a new packet or a chunk of an existing one.

                    if (numPackets == 0)

                    {

                        // The first word in the data stream is the number of packets

                        numPackets = BitConverter.ToInt32(packet, 0);

                        offset = 4;

                        incompleteCount = 0;

                        f1.StartNewPackets();

                    } 

                    else 

                    {

                        // We havent finished processing packets, so check if we have any extra bytes stored in our incomplete buffer.

                        offset =- incompleteCount;

                    }



                    eq.BeginProcessPacket();



                    for (; (offset + SIZE_OF_PACKET) <= (bytes); offset += SIZE_OF_PACKET) 

                    {

                        SPAWNINFO si = new SPAWNINFO();

                        if (offset < 0) 

                        {

                            // copy the missing chunk of the incomplete packet to the incomplete packet buffer

                            try {

                                if (incompleteCount > 0 && packet.Length > 0)

                                    Array.Copy(packet, 0, incompletebuffer, incompleteCount, (SIZE_OF_PACKET - incompleteCount));

                            }

                            catch (Exception ex) {LogLib.WriteLine("Error in ProcessPacket() Copy Incomplete packet buffer: " ,ex);} 

                            

                            incompleteCount = 0;

                            

                            if (incompletebuffer.Length == 0) {

                                numPackets = 0;

                                break;

                            }

   

                            si.frombytes(incompletebuffer, 0);

                        } 

                        else 

                        {

                            si.frombytes(packet, offset);

                        }



                        numProcessed ++;

                        

                        if (si.flags == SPAWNINFO.PacketType.Version)
                            CheckVersion(si.SpawnID);
                        else
                            f1.ProcessPacket(si, update_hidden);



                    }

                    f1.ProcessSpawnList();

                    f1.ProcessGroundItemList();

                    //f1.ProcessSpawnTimer();

                }

            }

            catch (Exception ex) {LogLib.WriteLine("Error in ProcessPacket(): ", ex);}

            if (numProcessed < numPackets) 

            {

                if (offset < bytes) 

                {

                    // Copy unprocessed bytes into the incomplete buffer. A negative offset means this
                    // read was too small to finish the stored record, so add to what is already there.

                    int storedCount = offset < 0 ? incompleteCount : 0;

                    int sourceOffset = Math.Max(offset, 0);

                    incompleteCount = bytes - offset;

                    try 

                    {

                        //if (incompleteCount > 0 && offset > 0 && (offset + incompleteCount) < incompletebuffer.Length)

                        Array.Copy(packet, sourceOffset, incompletebuffer, storedCount, bytes - sourceOffset);

                    }

                    catch (Exception ex) 

                    {

                        LogLib.WriteLine("Error in ProcessPacket(): Copy to Incomplete Buffer: ", ex);

                        LogLib.WriteLine("Packet Size: " + packet.Length.ToString() + " Offset: " + offset);

                        LogLib.WriteLine("Buffer Size: " + incompletebuffer.Length.ToString() + " Incomplete Size: " + incompleteCount);

                    }

                }   

            } 

            else 

            {

                // Finished proceessing the request

                RequestPending = false;

                if (update_hidden)
                    update_hidden = false;

                numPackets=numProcessed=0;

                incompleteCount = 0;
                // Make sure that the incomplete buffer is actually empty
                if (incompletebuffer.Length > 0)
                    for (int pp = 0; pp < incompletebuffer.Length; pp++)
                        incompletebuffer[pp] = 0;

                f1.checkMobs();

                f1.mapCon.Invalidate();

            }

        }  

    }

}