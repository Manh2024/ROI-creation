using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

using OpenCvSharp;
using Size = OpenCvSharp.Size;
using Point = OpenCvSharp.Point;
using System.Windows.Shapes;



namespace Create_ROI
{
    public partial class Form1 : Form
    {
        // ===== CLASS ROI =====
        public class PinROI
        {
            public int Id { get; set; }
            public System.Drawing.Rectangle Rect { get; set; }
        }

        // ===== BIẾN TOAN CUC =====
        Mat srcImage;
        private List<PinROI> pinROIs = new List<PinROI>();
        private Image originalImage;
        private int roiSize = 80; // kích thước ROI (pixel)
        private int roiId = 1;

        public Form1()
        {
            InitializeComponent();
        }

        private void btnLoadImage_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.bmp;*.png;*.jpg";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                originalImage = Image.FromFile(ofd.FileName);
                pictureBox1.Image = (Image)originalImage.Clone();

                pinROIs.Clear();
                roiId = 1;
                LoadImage(ofd.FileName);
            }
        }

        private void pictureBox1_MouseClick(object sender, MouseEventArgs e)
        {
            if (pictureBox1.Image == null) return;

            System.Drawing.Point imgPoint = TranslateZoomMousePosition(e.Location);
            int x = imgPoint.X - roiSize / 2;
            int y = imgPoint.Y - roiSize / 2;
            
            System.Drawing.Rectangle roiRect = new System.Drawing.Rectangle(x, y, roiSize, roiSize);

            PinROI roi = new PinROI()
            {
                Id = roiId++,
                Rect = roiRect
            };

            pinROIs.Add(roi);
            DrawROIs();
        }

        private void DrawROIs()
        {
            Bitmap bmp = new Bitmap(originalImage);

            using (Graphics g = Graphics.FromImage(bmp))
            {
                foreach (var roi in pinROIs)
                {
                    var pen = new Pen(Color.Red, 5);
                    g.DrawRectangle(pen, roi.Rect);

                    g.DrawString(
                        roi.Id.ToString(),
                        new Font("Arial", 20, System.Drawing.FontStyle.Bold),
                        Brushes.Yellow,
                        roi.Rect.X,
                        roi.Rect.Y - 15
                    );
                }
            }

            pictureBox1.Image = bmp;
        }

        private System.Drawing.Point TranslateZoomMousePosition(System.Drawing.Point coordinates)
        {
            if (pictureBox1.Image == null)
                return coordinates;

            float imageAspect = (float)pictureBox1.Image.Width / pictureBox1.Image.Height;
            float controlAspect = (float)pictureBox1.Width / pictureBox1.Height;

            int renderedWidth, renderedHeight;
            int offsetX = 0, offsetY = 0;

            if (imageAspect > controlAspect)
            {
                renderedWidth = pictureBox1.Width;
                renderedHeight = (int)(pictureBox1.Width / imageAspect);
                offsetY = (pictureBox1.Height - renderedHeight) / 2;
            }
            else
            {
                renderedHeight = pictureBox1.Height;
                renderedWidth = (int)(pictureBox1.Height * imageAspect);
                offsetX = (pictureBox1.Width - renderedWidth) / 2;
            }

            float scaleX = (float)pictureBox1.Image.Width / renderedWidth;
            float scaleY = (float)pictureBox1.Image.Height / renderedHeight;

            int x = (int)((coordinates.X - offsetX) * scaleX);
            int y = (int)((coordinates.Y - offsetY) * scaleY);

            return new System.Drawing.Point(x, y);
        }

        private void btnClearROI_Click(object sender, EventArgs e)
        {
            if (pinROIs.Count != 0) 
            {
                pinROIs.Clear();
                DrawROIs();
            }
            else
            {
                MessageBox.Show("No ROIs for clear!");
            }
        }

        private void btnSaveROI_Click(object sender, EventArgs e)
        {
            if (pinROIs.Count == 0)
            {
                MessageBox.Show("Chưa có ROI nào!");
                return;
            }

            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "JSON File|*.json";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                string json = JsonConvert.SerializeObject(pinROIs, Newtonsoft.Json.Formatting.Indented);
                File.WriteAllText(sfd.FileName, json);

                MessageBox.Show("Lưu ROI thành công!");
            }
        }

        // Load Roi from json file.
        private void LoadROI(string path)
        {
            string json = File.ReadAllText(path);
            pinROIs = JsonConvert.DeserializeObject<List<PinROI>>(json);
        }
        // Load image from the path
        private void LoadImage(string path)
        {
            srcImage = Cv2.ImRead(path);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }
        private bool HasPin(Mat roi)
        {
            Mat gray = new Mat();
            Mat bin = new Mat();

            Cv2.CvtColor(roi, gray, ColorConversionCodes.BGR2GRAY);
            Cv2.GaussianBlur(gray, gray, new Size(5, 5), 0);
            Cv2.Threshold(gray, bin, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);

            int whitePixel = Cv2.CountNonZero(bin);

            // NGƯỠNG – TÙY SẢN PHẨM
            return whitePixel > (roi.Width * roi.Height * 0.15);
        }

        private Bitmap CheckMissingPin()
        {
            Mat result = srcImage.Clone();

            foreach (var roi in pinROIs)
            {
                Rect r = new Rect(
                    roi.Rect.X,
                    roi.Rect.Y,
                    roi.Rect.Width,
                    roi.Rect.Height
                );

                Mat roiMat = new Mat(srcImage, r);

                bool hasPin = HasPin(roiMat);

                if (!hasPin)
                {
                    // THIẾU PIN → VẼ ĐỎ
                    Cv2.Rectangle(result, r, Scalar.Red, 3);

                    Cv2.PutText(
                        result,
                        "Missing",
                        new Point(r.X, r.Y - 5),
                        HersheyFonts.HersheySimplex,
                        0.6,
                        Scalar.Red,
                        2
                    );
                }
                else
                {
                    // OK
                    Cv2.Rectangle(result, r, Scalar.Yellow, 5);
                }
            }
            //return BitmapConverter.ToBitmap(result);
            return MatToBitmap_NoExtensions(result);
        }
        private Bitmap MatToBitmap_NoExtensions(Mat mat)
        {
            return new Bitmap(mat.Width, mat.Height, (int)mat.Step(),
                System.Drawing.Imaging.PixelFormat.Format24bppRgb,
                mat.Data);
        }

        private void btnPinCheck_Click(object sender, EventArgs e)
        {

            DialogResult result = openFileDialog1.ShowDialog();
            if (result == DialogResult.OK) // Test result.
            {
                LoadROI(openFileDialog1.FileName);
            }
            if (pinROIs.Count==0) return;
            var bitmapResult = CheckMissingPin();
            pictureBox1.Image = bitmapResult;
        }
    }
}
