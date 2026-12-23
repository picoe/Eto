using NUnit.Framework;
namespace Eto.Test.UnitTests.Drawing
{
	[TestFixture]
	public class BitmapTests : TestBase
	{
		[Test]
		public void TestClone32Bit()
		{
			var image = TestIcons.Textures;
			var clone = image.Clone();
			ValidateImages(image, clone);
		}

		[Test]
		public void TestClone8BitIndexed()
		{
			var image = TestIcons.TexturesIndexed;
			var clone = image.Clone();
			ValidateImages(image, clone);
		}

		[TestCase(0, 0, 128, 128)]
		[TestCase(32, 32, 64, 64)]
		[TestCase(32, 32, 96, 64)]
		[TestCase(32, 32, 64, 96)]
		[TestCase(0, 0, 96, 64)]
		[TestCase(0, 0, 64, 96)]
		public void TestClone32BitRectangle(int x, int y, int width, int height)
		{
			var image = TestIcons.Textures;
			var rect = new Rectangle(x, y, width, height);
			var clone = image.Clone(rect);
			ValidateImages(image, clone, rect);
		}

		[TestCase(0, 0, 128, 128)]
		[TestCase(32, 32, 64, 64)]
		[TestCase(32, 32, 96, 64)]
		[TestCase(32, 32, 64, 96)]
		[TestCase(0, 0, 96, 64)]
		[TestCase(0, 0, 64, 96)]
		public void TestClone8BitIndexedRectangle(int x, int y, int width, int height)
		{
			var image = TestIcons.TexturesIndexed;
			var rect = new Rectangle(x, y, width, height);
			var clone = image.Clone(rect);
			ValidateImages(image, clone, rect);
		}

		[TestCase(1.0f, 0.0f, 0.0f)]
		[TestCase(0.0f, 1.0f, 0.0f)]
		[TestCase(0.0f, 0.0f, 1.0f)]
		[TestCase(0.0f, 1.0f, 1.0f)]
		[TestCase(1.0f, 0.0f, 1.0f)]
		[TestCase(1.0f, 1.0f, 0.0f)]
		public void TestGetPixelWithLock24bit(float red, float green, float blue)
		{
			var colorSet = new Color(red, green, blue);

			var image = new Bitmap(new Size(1, 1), PixelFormat.Format24bppRgb);
			image.SetPixel(0, 0, colorSet);

			using (var data = image.Lock())
			{
				var colorGet = data.GetPixel(0, 0);

				if (colorSet != colorGet)
				{
					Assert.Fail($"Pixels are not the same (SetPixel: {colorSet}, GetPixel: {colorGet})");
				}
			}
		}

		[TestCase(1.0f, 0.0f, 0.0f)]
		[TestCase(0.0f, 1.0f, 0.0f)]
		[TestCase(0.0f, 0.0f, 1.0f)]
		[TestCase(0.0f, 1.0f, 1.0f)]
		[TestCase(1.0f, 0.0f, 1.0f)]
		[TestCase(1.0f, 1.0f, 0.0f)]
		public void TestGetPixelWithoutLock24bit(float red, float green, float blue)
		{
			var colorSet = new Color(red, green, blue);

			var image = new Bitmap(new Size(1, 1), PixelFormat.Format24bppRgb);
			image.SetPixel(0, 0, colorSet);

			var colorGet = image.GetPixel(0, 0);

			if (colorSet != colorGet)
			{
				Assert.Fail($"Pixels are not the same (SetPixel: {colorSet}, GetPixel: {colorGet})");
			}
		}

		[TestCase(1.0f, 0.0f, 0.0f, 1.0f)]
		[TestCase(0.0f, 1.0f, 0.0f, 0.5f)]
		// [TestCase(0.0f, 0.0f, 1.0f, 0.0f)]
		[TestCase(0.0f, 1.0f, 1.0f, 1.0f)]
		[TestCase(1.0f, 0.0f, 1.0f, 0.5f)]
		// [TestCase(1.0f, 1.0f, 0.0f, 0.0f)]
		public void TestGetPixelWithLock32bit(float red, float green, float blue, float alpha)
		{
			var colorSet = new Color(red, green, blue, alpha);

			var image = new Bitmap(new Size(1, 1), PixelFormat.Format32bppRgba);
			image.SetPixel(0, 0, colorSet);

			using (var data = image.Lock())
			{
				var colorGet = data.GetPixel(0, 0);

				if (colorSet != colorGet)
				{
					Assert.Fail($"Pixels are not the same (SetPixel: {colorSet}, GetPixel: {colorGet})");
				}
			}
		}

		[TestCase(1.0f, 0.0f, 0.0f, 1.0f)]
		[TestCase(0.0f, 1.0f, 0.0f, 20f / 255f)]
		// [TestCase(0.0f, 0.0f, 1.0f, 0.0f)]
		[TestCase(0.0f, 1.0f, 1.0f, 1.0f)]
		[TestCase(1.0f, 0.0f, 1.0f, 20f / 255f)]
		// [TestCase(1.0f, 1.0f, 0.0f, 0.0f)]
		public void TestGetPixelWithoutLock32bit(float red, float green, float blue, float alpha)
		{
			var colorSet = new Color(red, green, blue, alpha);

			var image = new Bitmap(new Size(1, 1), PixelFormat.Format32bppRgba);
			image.SetPixel(0, 0, colorSet);

			var colorGet = image.GetPixel(0, 0);

			if (colorSet != colorGet)
			{
				Assert.Fail($"Pixels are not the same (SetPixel: {colorSet}, GetPixel: {colorGet})");
			}
		}

		static void ValidateImages(Bitmap image, Bitmap clone, Rectangle? rect = null)
		{
			var testRect = rect ?? new Rectangle(image.Size);
			using (var imageData = image.Lock())
			using (var cloneData = clone.Lock())
			{
				if (imageData.BytesPerPixel == 1)
				{
					unsafe
					{
						// test pixels directly
						byte* imageptr = (byte*)imageData.Data;
						imageptr += testRect.Top * imageData.ScanWidth + testRect.Left;
						byte* cloneptr = (byte*)cloneData.Data;
						for (int y = 0; y < testRect.Height; y++)
						{
							byte* imagerow = imageptr;
							byte* clonerow = cloneptr;
							for (int x = 0; x < testRect.Width; x++)
							{
								var imagePixel = *(imagerow++);
								var clonePixel = *(clonerow++);
								if (imagePixel != clonePixel)
								{
									Assert.Fail($"Image pixels are not the same at position {x},{y} (source: {imagePixel}, clone: {clonePixel})");
								}
							}
							imageptr += imageData.ScanWidth;
							cloneptr += cloneData.ScanWidth;
						}
					}
				}
				else
					for (int x = 0; x < testRect.Width; x++)
						for (int y = 0; y < testRect.Height; y++)
						{
							var imagePixel = imageData.GetPixel(x + testRect.Left, y + testRect.Top);
							var clonePixel = cloneData.GetPixel(x, y);
							if (imagePixel != clonePixel)
								Assert.Fail($"Image pixels are not the same at position {x},{y} (source: {imagePixel}, clone: {clonePixel})");
						}
			}
		}

		[Test]
		public void BitmapFromBackgroundThreadShouldBeUsable()
		{
			// we are running tests in a background thread already, just generate it there.
			var bmp = new Bitmap(100, 100, PixelFormat.Format32bppRgba);
			using (var g = new Graphics(bmp))
			{
				g.DrawLine(Colors.Blue, 0, 0, 100, 100);
			}

			// test showing it on a form
			Shown(f => new ImageView { Image = bmp });
		}

		[Test]
		public void BitmapShouldBeEditableFromUIThread()
		{
			// we are running tests in a background thread already, just generate it there.
			var bmp = new Bitmap(100, 100, PixelFormat.Format32bppRgba);
			// test showing it on a form
			Shown(
				f =>
				{
					using (var g = new Graphics(bmp))
					{
						g.DrawLine(Colors.Blue, 0, 0, 100, 100);
					}

					return new ImageView { Image = bmp };
				});
		}

		[Test]
		public async Task BitmapShouldAllowMultipleThreads()
		{
			var bmp = new Bitmap(30, 30, PixelFormat.Format32bppRgba);
			await Task.Run(() =>
			{
				using (var g = new Graphics(bmp))
				{
					g.FillRectangle(Colors.Blue, 0, 0, 10, 10);
				}
			});
			await Task.Run(() =>
			{
				using (var g = new Graphics(bmp))
				{
					g.FillRectangle(Colors.Green, 10, 0, 10, 10);
				}
			});

			await Task.Run(() =>
			{
				using (var bd = bmp.Lock())
				{
					for (int y = 0; y < 10; y++)
						for (int x = 20; x < 30; x++)
							bd.SetPixel(x, y, Colors.Red);
				}
			});

			// Application.Instance.Invoke(() =>
			// {
			// 	var dlg = new Dialog();
			// 	dlg.Content = new TableLayout(
			// 		new TableRow(new ImageView { Image = bmp })
			// 	);
			// 	dlg.ShowModal(Application.Instance.MainForm);
			// });

			// test output in test thread
			Assert.That(bmp.GetPixel(0, 0), Is.EqualTo(Colors.Blue), "#1");
			Assert.That(bmp.GetPixel(10, 0), Is.EqualTo(Colors.Green), "#2");
			Assert.That(bmp.GetPixel(20, 0), Is.EqualTo(Colors.Red), "#3");

			using (var bd = bmp.Lock())
			{
				Assert.That(bd.GetPixel(0, 0), Is.EqualTo(Colors.Blue), "#4");
				Assert.That(bd.GetPixel(10, 0), Is.EqualTo(Colors.Green), "#5");
				Assert.That(bd.GetPixel(20, 0), Is.EqualTo(Colors.Red), "#6");
			}

			await Task.Run(() => Shown(f => new ImageView { Image = bmp },
				iv =>
				{

					// also test in UI thread
					Assert.That(bmp.GetPixel(0, 0), Is.EqualTo(Colors.Blue), "#7");
					Assert.That(bmp.GetPixel(10, 0), Is.EqualTo(Colors.Green), "#8");
					Assert.That(bmp.GetPixel(20, 0), Is.EqualTo(Colors.Red), "#9");

					using (var bd = bmp.Lock())
					{
						Assert.That(bd.GetPixel(0, 0), Is.EqualTo(Colors.Blue), "#10");
						Assert.That(bd.GetPixel(10, 0), Is.EqualTo(Colors.Green), "#11");
						Assert.That(bd.GetPixel(20, 0), Is.EqualTo(Colors.Red), "#12");
					}
				}));
		}

		[Test]
		public void LockShouldThrowIfCalledWhileLocked()
		{
			Invoke(() =>
			{
				var bmp = new Bitmap(30, 30, PixelFormat.Format32bppRgba);

				using (var bd = bmp.Lock())
				{
					Assert.Throws<InvalidOperationException>(() => bmp.Lock());
				}
			});
		}

		[Test]
		public void LockShouldNowThrowIfCalledSequentially()
		{
			Invoke(() =>
			{
				var bmp = new Bitmap(30, 30, PixelFormat.Format32bppRgba);

				using (var bd = bmp.Lock())
				{
					for (int y = 0; y < 10; y++)
						for (int x = 0; x < 10; x++)
							bd.SetPixel(x, y, Colors.Red);
				}

				using (var bd = bmp.Lock())
				{
					for (int y = 0; y < 10; y++)
						for (int x = 10; x < 20; x++)
							bd.SetPixel(x, y, Colors.Blue);
				}

				// sanity check
				Assert.That(bmp.GetPixel(0, 0), Is.EqualTo(Colors.Red));
				Assert.That(bmp.GetPixel(10, 0), Is.EqualTo(Colors.Blue));
			});
		}

		[TestCase(PixelFormat.Format24bppRgb, 265, 16)]
		[TestCase(PixelFormat.Format32bppRgb, 265, 16)]
		[TestCase(PixelFormat.Format32bppRgba, 265, 16)]
		[TestCase(PixelFormat.Format24bppRgb, 256, 16)]
		[TestCase(PixelFormat.Format32bppRgb, 256, 16)]
		[TestCase(PixelFormat.Format32bppRgba, 256, 16)]
		public void LockShouldSetPixelsCorrectly(PixelFormat format, int width, int height)
		{
			Invoke(() =>
			{
				var bitmap = new Bitmap(width, height, format);
				// use Lock() to set pixels
				using (var bd = bitmap.Lock())
				{
					for (int i = 0; i < width; ++i)
					{
						for (int j = 0; j < height; ++j)
						{
							var c = j < height / 2 ? Colors.Red : Colors.Green;
							bd.SetPixel(i, j, c);
						}
					}
				}

				// use GetPixel() to get the pixel to verify (which is typically not implemented using lock())
				for (int i = 0; i < width; ++i)
				{
					for (int j = 0; j < height; ++j)
					{
						var c = j < height / 2 ? Colors.Red : Colors.Green;
						Assert.That(bitmap.GetPixel(i, j), Is.EqualTo(c), $"Pixel at {i},{j} is incorrect");
					}
				}
			});
		}

		[TestCase(PixelFormat.Format24bppRgb, 265, 16)]
		[TestCase(PixelFormat.Format32bppRgb, 265, 16)]
		[TestCase(PixelFormat.Format32bppRgba, 265, 16)]
		[TestCase(PixelFormat.Format24bppRgb, 256, 16)]
		[TestCase(PixelFormat.Format32bppRgb, 256, 16)]
		[TestCase(PixelFormat.Format32bppRgba, 256, 16)]
		public void LockShouldGetPixelsCorrectly(PixelFormat format, int width, int height)
		{
			Invoke(() =>
			{
				var bitmap = new Bitmap(width, height, format);
				for (int i = 0; i < width; ++i)
				{
					for (int j = 0; j < height; ++j)
					{
						var c = j < height / 2 ? Colors.Red : Colors.Green;
						bitmap.SetPixel(i, j, c);
					}
				}

				using (var bd = bitmap.Lock())
				{
					for (int i = 0; i < width; ++i)
					{
						for (int j = 0; j < height; ++j)
						{
							var c = j < height / 2 ? Colors.Red : Colors.Green;
							Assert.That(bd.GetPixel(i, j), Is.EqualTo(c), $"Pixel at {i},{j} is incorrect");
						}
					}
				}
			});
		}

		[Test]
		public void SizeShouldBeInPixels()
		{
			Invoke(() =>
			{
				Assert.That(TestIcons.Logo288Bitmap.Size, Is.EqualTo(new Size(128, 128)));

				Assert.That(TestIcons.LogoBitmap.Size, Is.EqualTo(new Size(128, 128)));
			});
		}

		[Test, ManualTest]
		public void UsingDisposedMemoryStreamShouldShowImage()
		{
			ManualForm("Image should be shown", form =>
			{
				Bitmap bitmap;
				using (var ms = new MemoryStream())
				{
					// use a seperate memory stream that we dispose
					GetType().Assembly.GetManifestResourceStream("Eto.Test.Images.TestImage.png").CopyTo(ms);
					ms.Position = 0;
					bitmap = new Bitmap(ms);
				}
				var imageView = new ImageView();

				imageView.Image = bitmap;

				return imageView;
			});
		}
		[Test, ManualTest]
		public void UsingLockOnExistingImageShouldWork()
		{
			ManualForm("Test image should be shown with a blue square in the middle", form =>
			{
				var bitmap = TestIcons.TestImage;
				using (var bd = bitmap.Lock())
				{
					var size = bitmap.Size;
					var squareSize = size / 2;
					var offset = (size - squareSize) / 2;
					for (int x = 0; x < squareSize.Width; x++)
						for (int y = 0; y < squareSize.Height; y++)
						{
							bd.SetPixel(x + offset.Width, y + offset.Height, Colors.Blue);
						}
				}

				var imageView = new ImageView();

				imageView.Image = bitmap;

				return imageView;
			});
		}

		[Test]
		public void LockAndGraphicsShouldHaveCorrectAlpha()
		{
			var imgSize = 300;
			var halfSize = imgSize / 2;
			var bmp = new Bitmap(imgSize, imgSize, PixelFormat.Format32bppRgba);
			Bitmap savedBitmap = null;

			void GetSavedBitmap()
			{
				var stream = new MemoryStream();
				bmp.Save(stream, ImageFormat.Png);
				stream.Position = 0;
				savedBitmap = new Bitmap(stream);

				// For troubleshooting:
				// bmp.Save(Path.Combine(EtoEnvironment.GetFolderPath(EtoSpecialFolder.Downloads), "LockAndGraphicsShouldHaveCorrectAlpha.png"), ImageFormat.Png);
				// Application.Instance.Invoke(() =>
				// {
				// 	var dlg = new Dialog();
				// 	dlg.Content = new TableLayout(
				// 		new TableRow("Memory", "After Save"),
				// 		new TableRow(new ImageView { Image = bmp }, new ImageView { Image = savedBitmap })
				// 	);
				// 	dlg.ShowModal(Application.Instance.MainForm);
				// });
			}

			void TestPixels(Color topLeft, Color topRight, Color bottomLeft, Color bottomRight, string test)
			{
				Assert.That(bmp, Is.Not.Null);
				Assert.That(savedBitmap, Is.Not.Null);

				Assert.That(bmp.GetPixel(0, 0), Is.EqualTo(topLeft), test + ".1.1");
				Assert.That(bmp.GetPixel(halfSize, 0), Is.EqualTo(topRight), test + ".1.2");
				Assert.That(bmp.GetPixel(0, halfSize), Is.EqualTo(bottomLeft), test + ".1.3");
				Assert.That(bmp.GetPixel(halfSize, halfSize), Is.EqualTo(bottomRight), test + ".1.4");

				Assert.That(savedBitmap.GetPixel(0, 0), Is.EqualTo(topLeft), test + ".2.1");
				Assert.That(savedBitmap.GetPixel(halfSize, 0), Is.EqualTo(topRight), test + ".2.2");
				Assert.That(savedBitmap.GetPixel(0, halfSize), Is.EqualTo(bottomLeft), test + ".2.3");
				Assert.That(savedBitmap.GetPixel(halfSize, halfSize), Is.EqualTo(bottomRight), test + ".2.4");

				using (var bd = bmp.Lock())
				{
					Assert.That(bd.GetPixel(0, 0), Is.EqualTo(topLeft), test + ".3.1");
					Assert.That(bd.GetPixel(halfSize, 0), Is.EqualTo(topRight), test + ".3.2");
					Assert.That(bd.GetPixel(0, halfSize), Is.EqualTo(bottomLeft), test + ".3.3");
					Assert.That(bd.GetPixel(halfSize, halfSize), Is.EqualTo(bottomRight), test + ".3.4");
				}
				using (var bd = savedBitmap.Lock())
				{
					Assert.That(bd.GetPixel(0, 0), Is.EqualTo(topLeft), test + ".4.1");
					Assert.That(bd.GetPixel(halfSize, 0), Is.EqualTo(topRight), test + ".4.2");
					Assert.That(bd.GetPixel(0, halfSize), Is.EqualTo(bottomLeft), test + ".4.3");
					Assert.That(bd.GetPixel(halfSize, halfSize), Is.EqualTo(bottomRight), test + ".4.4");
				}
			}

			var emptyColor = new Color();

			var redColor = Color.FromArgb(0x20FF0000);
			using (var bd = bmp.Lock())
			{
				for (int x = 0; x < halfSize; x++)
					for (int y = 0; y < halfSize; y++)
						bd.SetPixel(x, y, redColor);
			}

			GetSavedBitmap();
			TestPixels(redColor, emptyColor, emptyColor, emptyColor, "#1");

			var blueColor = Color.FromArgb(unchecked((int)0x800000FF));
			using (var graphics = new Graphics(bmp))
			{
				graphics.FillRectangle(blueColor, halfSize, halfSize, halfSize, halfSize);
			}

			GetSavedBitmap();
			TestPixels(redColor, emptyColor, emptyColor, blueColor, "#2");

			var greenColor = Color.FromArgb(unchecked((int)0xC000FF00));
			using (var bd = bmp.Lock())
			{
				for (int x = 0; x < halfSize; x++)
					for (int y = halfSize; y < imgSize; y++)
						bd.SetPixel(x, y, greenColor);
			}

			GetSavedBitmap();
			TestPixels(redColor, emptyColor, greenColor, blueColor, "#3");
		}

		[TestCase(PixelFormat.Format24bppRgb, 24)]
		[TestCase(PixelFormat.Format32bppRgb, 32)]
		[TestCase(PixelFormat.Format32bppRgba, 32)]
		public void BitmapShouldHaveCorrectBits(PixelFormat format, int expectedBits)
		{
			Invoke(() =>
			{
				var bitmap = new Bitmap(10, 10, format);
				using var bd = bitmap.Lock();
				Assert.That(bd.BitsPerPixel, Is.EqualTo(expectedBits));
			});
		}

		[TestCase(PixelFormat.Format24bppRgb)]
		[TestCase(PixelFormat.Format32bppRgb)]
		public void BitmapShouldNotHaveTransparency(PixelFormat format)
		{
			Invoke(() =>
			{
				var bitmap = new Bitmap(10, 10, format);
				using (var bd = bitmap.Lock())
				{
					var color = Color.FromArgb(0, 0, 255, 255); // fully transparent blue
					bd.SetPixel(0, 0, color);
				}
				var ms = new MemoryStream();
				bitmap.Save(ms, ImageFormat.Png);
				ms.Position = 0;

				var loadedBitmap = new Bitmap(ms);
				using (var bdLoaded = loadedBitmap.Lock())
				{
					var gottenColor = bdLoaded.GetPixel(0, 0);
					Assert.That(gottenColor.Ab, Is.EqualTo(255), "Alpha should be 255");
					Assert.That(gottenColor.Rb, Is.EqualTo(0), "Red should be 0");
					Assert.That(gottenColor.Gb, Is.EqualTo(0), "Green should be 0");
					Assert.That(gottenColor.Bb, Is.EqualTo(255), "Blue should be 255");
				}
			});
		}

		[TestCase(PixelFormat.Format24bppRgb)]
		[TestCase(PixelFormat.Format32bppRgb)]
		[TestCase(PixelFormat.Format32bppRgba)]
		public void BitmapPixelsShouldRoundtripWithBitmapDataGetPixel(PixelFormat format) => Invoke(() =>
		{
			var bitmap = new Bitmap(10, 10, format);
			using var bd = bitmap.Lock();
			var color = Color.FromArgb(255, 0, 255, 128); // semi-transparent magenta
			bd.SetPixel(0, 0, color);
			var gottenColor = bd.GetPixel(0, 0);
			Assert.That(gottenColor.Rb, Is.EqualTo(255), "Red should be 255");
			Assert.That(gottenColor.Gb, Is.EqualTo(0), "Green should be 0");
			Assert.That(gottenColor.Bb, Is.EqualTo(255), "Blue should be 255");
		});

		[Test]
		public void ScaledTranslucentImageShouldKeepColors() => Invoke(() =>
		{
			// scaling overshoots at the edge between black and white, which can leave a channel above its alpha
			using var source = new Bitmap(20, 20, PixelFormat.Format32bppRgba);
			using (var bd = source.Lock())
			{
				for (int y = 0; y < 20; y++)
					for (int x = 0; x < 20; x++)
						bd.SetPixel(x, y, x < 10 ? Color.FromArgb(0, 0, 0, 128) : Color.FromArgb(255, 255, 255, 128));
			}

			using var scaled = new Bitmap(30, 30, PixelFormat.Format32bppRgba);
			using (var g = new Graphics(scaled))
			{
				g.ImageInterpolation = ImageInterpolation.High;
				g.DrawImage(source, 0, 0, 30, 30);
			}

			void TestPixels(Func<int, int, Color> getPixel, string test)
			{
				for (int y = 1; y < 29; y++)
				{
					for (int x = 1; x < 29; x++)
					{
						var color = getPixel(x, y);
						Assert.That(new[] { color.Gb, color.Bb }, Is.All.EqualTo(color.Rb), $"{test}: pixel at {x},{y} should be gray");
						if (x >= 16)
							Assert.That(color.Rb, Is.GreaterThan(200), $"{test}: pixel at {x},{y} should be light");
					}
				}
			}

			using (var bd = scaled.Lock())
				TestPixels(bd.GetPixel, "Lock");
			TestPixels(scaled.GetPixel, "GetPixel");

			using var stream = new MemoryStream();
			scaled.Save(stream, ImageFormat.Png);
			stream.Position = 0;
			using var saved = new Bitmap(stream);
			TestPixels(saved.GetPixel, "Save");
		});

		[TestCase(PixelFormat.Format24bppRgb, true)]
		[TestCase(PixelFormat.Format32bppRgb, true)]
		[TestCase(PixelFormat.Format32bppRgba, true)]
		[TestCase(PixelFormat.Format24bppRgb, false)]
		[TestCase(PixelFormat.Format32bppRgb, false)]
		[TestCase(PixelFormat.Format32bppRgba, false)]
		public void BitmapPixelsShouldRoundtripWithGraphicsAndGetPixel(PixelFormat format, bool withAlpha) => Invoke(() =>
		{
			var bitmap = new Bitmap(10, 10, format);
			var color = Color.FromArgb(255, 0, 255, withAlpha ? 128 : 255); // semi-transparent magenta if withAlpha, otherwise fully opaque
			using (var g = new Graphics(bitmap))
			{
				g.Clear(Colors.Transparent);
				g.PixelOffsetMode = PixelOffsetMode.Half;
				g.FillRectangle(color, 0, 0, 10, 10);
			}
			var gottenColor = bitmap.GetPixel(2, 2);
			if (withAlpha && format != PixelFormat.Format32bppRgba)
			{
				// drawn with alpha, now we expect it to be blended with the non transparent background, so we should get a semi-transparent magenta instead of fully opaque
				Assert.That(gottenColor.Rb, Is.EqualTo(128), "Red should be 128");
				Assert.That(gottenColor.Gb, Is.EqualTo(0), "Green should be 0");
				Assert.That(gottenColor.Bb, Is.EqualTo(128), "Blue should be 128");
			}
			else
			{
				Assert.That(gottenColor.Rb, Is.EqualTo(255), "Red should be 255");
				Assert.That(gottenColor.Gb, Is.EqualTo(0), "Green should be 0");
				Assert.That(gottenColor.Bb, Is.EqualTo(255), "Blue should be 255");
			}
			if (format != PixelFormat.Format32bppRgba)
			{
				Assert.That(gottenColor.Ab, Is.EqualTo(255), "Alpha should be 255 for 24bpp or 32bpp without alpha");
			}
			else if (withAlpha)
			{
				Assert.That(gottenColor.Ab, Is.EqualTo(128), "Alpha should be 128 for 32bpp with alpha");
			}
			else
			{
				Assert.That(gottenColor.Ab, Is.EqualTo(255), "Alpha should be 255 for 32bpp without alpha");
			}
		});

		[TestCase(PixelFormat.Format24bppRgb, true)]
		[TestCase(PixelFormat.Format32bppRgb, true)]
		[TestCase(PixelFormat.Format32bppRgba, true)]
		[TestCase(PixelFormat.Format24bppRgb, false)]
		[TestCase(PixelFormat.Format32bppRgb, false)]
		[TestCase(PixelFormat.Format32bppRgba, false)]
		public void BitmapPixelsShouldRoundtripWithGraphicsAndLock(PixelFormat format, bool withAlpha) => Invoke(() =>
		{
			var bitmap = new Bitmap(10, 10, format);
			var color = Color.FromArgb(255, 0, 255, withAlpha ? 128 : 255); // semi-transparent magenta if withAlpha, otherwise fully opaque
			using (var g = new Graphics(bitmap))
			{
				g.Clear(Colors.Transparent);
				g.PixelOffsetMode = PixelOffsetMode.Half;
				g.FillRectangle(color, 0, 0, 10, 10);
			}
			using (var bd = bitmap.Lock())
			{
				var gottenColor = bd.GetPixel(2, 2);
				if (withAlpha && format != PixelFormat.Format32bppRgba)
				{
					// drawn with alpha, now we expect it to be blended with the non transparent background, so we should get a semi-transparent magenta instead of fully opaque
					Assert.That(gottenColor.Rb, Is.EqualTo(128), "Red should be 128");
					Assert.That(gottenColor.Gb, Is.EqualTo(0), "Green should be 0");
					Assert.That(gottenColor.Bb, Is.EqualTo(128), "Blue should be 128");
				}
				else
				{
					Assert.That(gottenColor.Rb, Is.EqualTo(255), "Red should be 255");
					Assert.That(gottenColor.Gb, Is.EqualTo(0), "Green should be 0");
					Assert.That(gottenColor.Bb, Is.EqualTo(255), "Blue should be 255");
				}
				if (format != PixelFormat.Format32bppRgba)
				{
					// no alpha channel, so the pixel is always opaque. Some backends leave the unused byte set to
					// the alpha it was drawn with, which is okay as long as the other values are correct.
					Warn.If(gottenColor.Ab, Is.Not.EqualTo(255), "Alpha should be 255 without an alpha channel, but 128 is okay as long as the other values are correct");
					Assert.That(gottenColor.Ab, withAlpha ? Is.EqualTo(255).Or.EqualTo(128) : Is.EqualTo(255), "Alpha should be 255 without an alpha channel, but 128 is okay as long as the other values are correct");
				}
				else if (withAlpha)
				{
					Assert.That(gottenColor.Ab, Is.EqualTo(128), "Alpha should be 128 for 32bpp with alpha");
				}
				else
				{
					Assert.That(gottenColor.Ab, Is.EqualTo(255), "Alpha should be 255 for 32bpp with alpha");
				}
			}
		});
	}
}
