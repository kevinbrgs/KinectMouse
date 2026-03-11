using Microsoft.Kinect;
using Microsoft.Kinect.Toolkit.Interaction; 
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;

namespace KinectMouse
{
    
    public class DummyInteractionClient : IInteractionClient
    {
        public InteractionInfo GetInteractionInfoAtLocation(int skeletonTrackingId, InteractionHandType handType, double x, double y)
        {
            var result = new InteractionInfo();
            result.IsGripTarget = true;
            result.IsPressTarget = true;
            return result;
        }
    }

    public partial class MainWindow : Window
    {
        KinectSensor sensor;
        InteractionStream interactionStream; 

        [DllImport("user32.dll")]
        static extern bool SetCursorPos(int X, int Y);
        [DllImport("user32.dll")]
        public static extern void mouse_event(int dwFlags, int dx, int dy, int cButtons, int dwExtraInfo);

        private const int MOUSEEVENTF_LEFTDOWN = 0x02;
        private const int MOUSEEVENTF_LEFTUP = 0x04;

        double screenWidth = SystemParameters.PrimaryScreenWidth;
        double screenHeight = SystemParameters.PrimaryScreenHeight;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
            Closing += MainWindow_Closing;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (KinectSensor.KinectSensors.Count > 0)
            {
                sensor = KinectSensor.KinectSensors[0];

                //Habilitar fluxos de dados normais
                sensor.DepthStream.Enable(DepthImageFormat.Resolution640x480Fps30);
                sensor.SkeletonStream.Enable();

                //Criar o InteractionStream
                interactionStream = new InteractionStream(sensor, new DummyInteractionClient());

                //Conectar os eventos
                sensor.DepthFrameReady += Sensor_DepthFrameReady;
                sensor.SkeletonFrameReady += Sensor_SkeletonFrameReady;
                interactionStream.InteractionFrameReady += InteractionStream_InteractionFrameReady;

                try { sensor.Start(); } catch { MessageBox.Show("Erro ao iniciar Kinect"); }
            }
        }

        
        private void Sensor_DepthFrameReady(object sender, DepthImageFrameReadyEventArgs e)
        {
            using (DepthImageFrame frame = e.OpenDepthImageFrame())
            {
                if (frame != null)
                {
                    try
                    {
                        // Passa os dados brutos para a biblioteca de interação processar
                        interactionStream.ProcessDepth(frame.GetRawPixelData(), frame.Timestamp);
                    }
                    catch (InvalidOperationException) { /* Ignorar quadros inválidos */ }
                }
            }
        }

        
        private void Sensor_SkeletonFrameReady(object sender, SkeletonFrameReadyEventArgs e)
        {
            using (SkeletonFrame frame = e.OpenSkeletonFrame())
            {
                if (frame != null)
                {
                    Skeleton[] skeletons = new Skeleton[frame.SkeletonArrayLength];
                    frame.CopySkeletonDataTo(skeletons);

                    // Passa os esqueletos para a biblioteca calcular a mão
                    interactionStream.ProcessSkeleton(skeletons, sensor.AccelerometerGetCurrentReading(), frame.Timestamp);
                }
            }
        }

        private void InteractionStream_InteractionFrameReady(object sender, InteractionFrameReadyEventArgs e)
        {
            using (InteractionFrame frame = e.OpenInteractionFrame())
            {
                if (frame != null)
                {
                    
                    UserInfo[] userInfo = new UserInfo[InteractionFrame.UserInfoArrayLength];

                    
                    frame.CopyInteractionDataTo(userInfo);

                    
                    foreach (var user in userInfo)
                    {
                     
                        if (user.SkeletonTrackingId > 0)
                        {
                            // Verifica mãos
                            foreach (var handPointer in user.HandPointers)
                            {
                                // Rastrear mão esquerda
                                if (handPointer.HandType == InteractionHandType.Left && handPointer.IsTracked)
                                {
                                    ProcessarMao(handPointer);
                                }
                            }
                        }
                    }
                }
            }
        }

        private void ProcessarMao(InteractionHandPointer hand)
        {
            //Mover o Mouse
            
            double x = hand.X;
            double y = hand.Y;

            int cursorX = (int)(x * screenWidth);
            int cursorY = (int)(y * screenHeight);

            SetCursorPos(cursorX, cursorY);

            //Detectar mão fechada
            if (hand.HandEventType == InteractionHandEventType.Grip)
            {
                //Clicar e Segurar
                mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0);
            }
            else if (hand.HandEventType == InteractionHandEventType.GripRelease)
            {
                //Soltar o clique
                mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);
            }
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (sensor != null)
            {
                sensor.Stop();
                sensor = null;
            }
        }
    }
}