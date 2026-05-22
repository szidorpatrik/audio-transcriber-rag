FROM rocm/dev-ubuntu-24.04:latest

# Added hipblas-dev and rocblas-dev dependencies
RUN apt update && apt install -y \
    git cmake build-essential ffmpeg curl \
    hipblas-dev rocblas-dev

WORKDIR /app
RUN git clone https://github.com/ggerganov/whisper.cpp
WORKDIR /app/whisper.cpp

ENV HIPCXX=/opt/rocm/llvm/bin/clang++
ENV HIP_PATH=/opt/rocm
# Explicitly forces compilation for RDNA 4 (RX 9070 XT)
ENV AMDGPU_TARGETS=gfx1201

RUN cmake -B build -DGGML_HIP=ON -DAMDGPU_TARGETS=gfx1201
RUN cmake --build build -j

EXPOSE 8080

CMD bash -c "if [ ! -f /models/ggml-large-v3-q5_0.bin ]; then \
    echo 'Downloading Whisper model...'; \
    mkdir -p /models && \
    curl -L -o /models/ggml-large-v3-q5_0.bin https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-large-v3-q5_0.bin; \
    fi && \
    ./build/bin/whisper-server -m /models/ggml-large-v3-q5_0.bin --host 0.0.0.0 --port 8080"
    