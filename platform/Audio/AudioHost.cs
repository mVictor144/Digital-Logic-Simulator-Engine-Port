// Вывод звука: замена AudioUnity.OnAudioFilterRead. Отдельный поток заполняет аудио-поток Raylib буферами,
// сэмплы берутся из AudioState.Sample(time) так же, как в оригинале (gain и ограничение уровня те же).
using System;
using System.Threading;
using Raylib_cs;

namespace DLS.Platform.Audio
{
	public sealed unsafe class AudioHost
	{
		const uint SampleRate = 44100;
		const int BufferFrames = 2048;

		const float Gain = 0.05f; // AudioUnity.gain
		const float ClipThreshold = 0.1f; // AudioUnity.clipThreshold

		readonly AudioState audioState;
		Thread thread;
		volatile bool running;
		AudioStream stream;
		bool deviceReady;

		public AudioHost(AudioState audioState)
		{
			this.audioState = audioState;
		}

		// Вызывать из главного потока после создания окна
		public void Start()
		{
			Raylib.InitAudioDevice();
			deviceReady = Raylib.IsAudioDeviceReady();
			if (!deviceReady)
			{
				Console.Error.WriteLine("[audio] Audio device not available - sound disabled.");
				return;
			}

			Raylib.SetAudioStreamBufferSizeDefault(BufferFrames);
			stream = Raylib.LoadAudioStream(SampleRate, 32, 1); // 32 бита = float, 1 канал
			Raylib.PlayAudioStream(stream);

			running = true;
			thread = new Thread(Run) { IsBackground = true, Name = "DLS_AudioThread" };
			thread.Start();
		}

		public void Stop()
		{
			running = false;
			thread?.Join(500);
			if (deviceReady)
			{
				Raylib.UnloadAudioStream(stream);
				Raylib.CloseAudioDevice();
				deviceReady = false;
			}
		}

		void Run()
		{
			float[] buffer = new float[BufferFrames];
			double audioTime = 0;
			double dt = 1.0 / SampleRate;

			while (running)
			{
				if (!Raylib.IsAudioStreamProcessed(stream))
				{
					Thread.Sleep(1);
					continue;
				}

				for (int i = 0; i < buffer.Length; i++)
				{
					float raw = Gain * audioState.Sample(audioTime);
					float amplitude = MathF.Abs(raw);
					float sample = amplitude > ClipThreshold ? ClipThreshold * MathF.Sign(raw) : raw;
					buffer[i] = sample;
					audioTime += dt;
				}

				fixed (float* p = buffer)
				{
					Raylib.UpdateAudioStream(stream, p, BufferFrames);
				}
			}
		}
	}
}
