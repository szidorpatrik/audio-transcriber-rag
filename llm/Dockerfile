FROM rocm/dev-ubuntu-24.04:latest

RUN apt update && apt install -y \
    git cmake build-essential curl libcurl4-openssl-dev libssl-dev \
    hipblas-dev rocblas-dev

WORKDIR /app

RUN git clone https://github.com/ggerganov/llama.cpp

WORKDIR /app/llama.cpp

ENV HIPCXX=/opt/rocm/llvm/bin/clang++
ENV HIP_PATH=/opt/rocm
ENV AMDGPU_TARGETS=gfx1201

RUN cmake -B build -DGGML_CURL=ON -DGGML_HIP=ON -DAMDGPU_TARGETS=gfx1201 -DCMAKE_BUILD_TYPE=Release
RUN cmake --build build -j$(nproc)

EXPOSE 8080

CMD ["bash", "-c", "if [ ! -f /models/qwen2.5-7b-instruct-q5_k_m-00001-of-00002.gguf ]; then \
    echo 'Downloading Qwen2.5-7B-Instruct (Q5_K_M)...'; \
    mkdir -p /models && \
    curl -L -o /models/qwen2.5-7b-instruct-q5_k_m-00001-of-00002.gguf \
        https://huggingface.co/Qwen/Qwen2.5-7B-Instruct-GGUF/resolve/main/qwen2.5-7b-instruct-q5_k_m-00001-of-00002.gguf && \
    curl -L -o /models/qwen2.5-7b-instruct-q5_k_m-00002-of-00002.gguf \
        https://huggingface.co/Qwen/Qwen2.5-7B-Instruct-GGUF/resolve/main/qwen2.5-7b-instruct-q5_k_m-00002-of-00002.gguf; \
fi && \
echo 'Starting llama-server with 64k context...' && \
./build/bin/llama-server \
    -m /models/qwen2.5-7b-instruct-q5_k_m-00001-of-00002.gguf \
    --host 0.0.0.0 \
    --port 8080 \
    -c 65536 \
    --rope-scaling yarn \
    --yarn-ext-factor 2.0 \
    --n-gpu-layers 999 \
    -fa on"]