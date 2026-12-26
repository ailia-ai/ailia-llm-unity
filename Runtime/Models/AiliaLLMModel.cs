/* ailia LLM model class */
/* Copyright 2024 AXELL CORPORATION */

using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using System.Threading;
using System.Runtime.InteropServices;

namespace ailiaLLM{

public class AiliaLLMChatMessage{
	public string role;
	public string content;
}

public class AiliaLLMMediaData{
    /**
     * \~japanese
     * @brief メディア種別（"image"または"audio"）。音声には対応projectorが必要です。
     *
     * \~english
     * @brief Media type ("image" or "audio"). Audio requires a compatible projector.
     */
    public string media_type;
	public string file_path;
	public byte[] data;
	public uint width;
	public uint height;
}

public class AiliaLLMMultimodalChatMessage{
	public string role;
	public string content;
	public List<AiliaLLMMediaData> media_data;
}

/**
 * \~japanese
 * @brief 選択可能なバックエンドの情報です。
 * @details idxはAiliaLLMModel.SetBackendに渡すインデックスです。
 *
 * \~english
 * @brief Information about an available backend.
 * @details Pass idx to AiliaLLMModel.SetBackend to select this backend.
 */
public class AiliaLLMBackendInfo{
	public string backend_name;
	public string device_name;
	public uint idx;
}

public class AiliaLLMModel : IDisposable
{
	/**
	 * \~japanese
	 * @brief 利用可能なバックエンドの一覧を取得します。
	 * @return バックエンド名、デバイス名、選択用インデックスの一覧
	 * @throw InvalidOperationException バックエンド情報の取得に失敗した場合
	 * @details モデルの作成前にも呼び出せます。選択する場合はCreateの後、Openの前に
	 *   一覧のidxをSetBackendに渡してください。
	 *
	 * \~english
	 * @brief Gets the available backends.
	 * @return Backend names, device names, and indices for selection
	 * @throw InvalidOperationException If backend enumeration fails
	 * @details This can be called before creating a model. To select a backend,
	 *   pass its idx to SetBackend after Create and before Open.
	 */
	public static List<AiliaLLMBackendInfo> GetBackendList() {
		uint count = 0;
		int status = AiliaLLM.ailiaLLMGetBackendCount(ref count);
		if (status != AiliaLLM.AILIA_LLM_STATUS_SUCCESS) {
			throw new InvalidOperationException("Failed to get backend count. Status: " + status);
		}

		var backends = new List<AiliaLLMBackendInfo>();
		for (uint i = 0; i < count; i++) {
			IntPtr backendName = IntPtr.Zero;
			status = AiliaLLM.ailiaLLMGetBackendName(ref backendName, i);
			if (status != AiliaLLM.AILIA_LLM_STATUS_SUCCESS || backendName == IntPtr.Zero) {
				throw new InvalidOperationException("Failed to get backend name at index " + i + ". Status: " + status);
			}

			IntPtr deviceName = IntPtr.Zero;
			status = AiliaLLM.ailiaLLMGetBackendDeviceName(ref deviceName, i);
			if (status != AiliaLLM.AILIA_LLM_STATUS_SUCCESS || deviceName == IntPtr.Zero) {
				throw new InvalidOperationException("Failed to get backend device name at index " + i + ". Status: " + status);
			}

			backends.Add(new AiliaLLMBackendInfo {
				backend_name = Marshal.PtrToStringAnsi(backendName),
				device_name = Marshal.PtrToStringAnsi(deviceName),
				idx = i
			});
		}
		return backends;
	}

	/**
	 * \~japanese
	 * @brief モデルを作成せずにデバイスのQNN成果物名を取得します。
	 * @return QNN成果物名
	 * @throw InvalidOperationException QNN非対応時、または未対応デバイスの場合
	 * @details QNNはAndroid arm64とWindows ARM64に対応します。
	 *
	 * \~english
	 * @brief Gets the device QNN artifact stem without creating a model.
	 * @return QNN artifact stem
	 * @throw InvalidOperationException If QNN is unavailable or the device is unsupported
	 * @details QNN is supported on Android arm64 and Windows ARM64.
	 */
	public static string GetQNNModelName() {
		IntPtr name = IntPtr.Zero;
		int status = AiliaLLM.ailiaLLMGetQNNModelName(ref name);
		if (status != AiliaLLM.AILIA_LLM_STATUS_SUCCESS || name == IntPtr.Zero) {
			throw new InvalidOperationException("Failed to get QNN model name. Status: " + status);
		}
		// Model names are ASCII. Copy the library-owned string; never free it.
		return Marshal.PtrToStringAnsi(name);
	}

	/**
	 * \~japanese
	 * @brief モデルを開かずに QNN または Neuron のデバイス識別名を取得します。
	 * \~english
	 * @brief Gets the device's QNN or Neuron model identifier without opening a model.
	 */
	public static string GetModelName() {
		IntPtr name = IntPtr.Zero;
		int status = AiliaLLM.ailiaLLMGetModelName(ref name);
		if (status != AiliaLLM.AILIA_LLM_STATUS_SUCCESS || name == IntPtr.Zero) {
			throw new InvalidOperationException("Failed to get model name. Status: " + status);
		}
		return Marshal.PtrToStringAnsi(name);
	}

	// instance
	IntPtr net = IntPtr.Zero;
	/**
	 * \~japanese
	 * @brief 最後のエラーの詳細を取得します。
	 * @return エラー詳細。詳細がない場合は空文字列。
	 *
	 * \~english
	 * @brief Gets details of the last error.
	 * @return Error details, or an empty string if unavailable.
	 */
	public string GetErrorDetail() {
		IntPtr detail = AiliaLLM.ailiaLLMGetErrorDetail(net);
		return detail == IntPtr.Zero ? "" : Marshal.PtrToStringAnsi(detail);
	}
	bool context_full = false;
	bool logging = true;
	byte [] buf = new byte[0];
	string before_text = "";

	/****************************************************************
	 * モデル
	 */

	/**
	* \~japanese
	* @brief インスタンスを作成します。
	* @return
	*   成功した場合はtrue、失敗した場合はfalseを返す。
	* @remark
	*   QNNを使用する場合は、この関数を呼び出したスレッドでCloseまたはDisposeを呼び出して解放してください。
	*   
	* \~english
	* @brief   Create a instance.
	* @return
	*   If this function is successful, it returns  true  , or  false  otherwise.
	* @remark
	*   When using QNN, call Close or Dispose on the same thread that called this function to release the instance.
	*/
	public bool Create(){
		if (net != IntPtr.Zero){
			Close();
		}

		int status = AiliaLLM.ailiaLLMCreate(ref net);
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMCreate failed " + status);
			}
			return false;
		}

		return true;
	}

	/**
	 * \~japanese
	 * @brief Openの前にCPUスレッド数を設定します。
	 * @param n_threads スレッド数（0は自動設定）。
	 * @return 成功した場合はtrue、失敗した場合はfalse。
	 * @details 未指定の場合も0として扱います。Androidでは高効率コア（高性能側のbig/prime）の数を使用します。
	 * 取得できない場合は既存のコア数判定を使用します。本体のDecode/Prefill、assistant、VLM/ALMのCPU推論スレッド数に同じ値を使用します。
	 *
	 * \~english
	 * @brief Sets the CPU thread count before Open.
	 * @param n_threads Thread count (0 selects automatically).
	 * @return True on success, or false on failure.
	 * @details The default is 0 when this method is not called. On Android, automatic selection uses the number of performance (big/prime) cores.
	 * If topology is unavailable, the existing core-count heuristic is used. Target decode/prefill, assistant and VLM/ALM CPU inference threads share this value.
	 */
	public bool SetNumThreads(uint n_threads){
		if (net == IntPtr.Zero){
			return false;
		}
		return AiliaLLM.ailiaLLMSetNumThreads(net, n_threads) == AiliaLLM.AILIA_LLM_STATUS_SUCCESS;
	}

	/**
	 * \~japanese
	 * @brief メモリモードを設定します。
	 * @param mode AILIA_LLM_MEMORY_MODE_DEFAULT（既定）または AILIA_LLM_MEMORY_MODE_LOW
	 * @details Create の後、Open の前に呼び出してください。
	 * LOW は GGUF 本体と MTP アシスタントの CPU 重みの再配置を無効にします。
	 * 推論速度や生成結果が変わる場合があります。
	 * @return 成功した場合はtrue、失敗した場合はfalse。
	 *
	 * \~english
	 * @brief Sets the memory mode.
	 * @param mode AILIA_LLM_MEMORY_MODE_DEFAULT (default) or AILIA_LLM_MEMORY_MODE_LOW
	 * @details Call this method after Create and before Open.
	 * LOW disables CPU weight repacking for the GGUF target and MTP assistant.
	 * Speed and generated tokens may change.
	 * @return True on success, or false on failure.
	 */
	public bool SetMemoryMode(uint mode){
		if (net == IntPtr.Zero){
			return false;
		}
		return AiliaLLM.ailiaLLMSetMemoryMode(net, mode) == AiliaLLM.AILIA_LLM_STATUS_SUCCESS;
	}

	/**
	 * \~japanese
	 * @brief Create後、Openの前にQNNのGraphSwitchingを設定します。既定値は無効です。
	 * @param enable 有効にする場合はtrue。
	 * @return 成功した場合はtrue。QNN非対応環境で有効化した場合やOpen後はfalse。
	 * @details LLM、MTP、画像・音声グラフに適用します。
	 * 無効時（既定値）はコンテキストを保持して速度を優先します。MTPを使用する場合はMTPを開く時点でLLM・MTPのコンテキストを、使用しない場合は最初の生成時または画像・音声の読み込み前にLLMのコンテキストを読み込みます。
	 * 有効時はコンテキストを必要時に読み込み、画像・音声とLLMの切り替え時に解放することでメモリ使用量を削減しますが、再ロードにより処理時間が増える場合があります。
	 * 画像・音声のコンテキストは、どちらの場合も初回使用時に読み込みます。
	 * メモリに余裕がない端末（SM8475のVLMなど）では有効にしてください。
	 * 無効化はQNN非対応環境でも成功します。
	 *
	 * \~english
	 * @brief Configures QNN graph switching after Create and before Open; disabled by default.
	 * @param enable True to enable.
	 * @return True on success, or false when enabling without QNN or the model is already open.
	 * @details Applies to LLM, MTP, vision and audio graphs.
	 * When disabled (default), contexts are retained to prioritize speed. The LLM context is
	 * loaded with the MTP context when the MTP model is opened, or otherwise on the first
	 * generation or before the first vision or audio input. When enabled, contexts are loaded when
	 * needed and released when switching between media and the LLM to reduce memory usage,
	 * but reloading may increase processing time. In both modes, vision and audio contexts
	 * are loaded on first use. Enable this on devices with limited memory (e.g. VLM on SM8475).
	 * Disabling succeeds without QNN.
	 */
	public bool SetQNNGraphSwitching(bool enable){
		if (net == IntPtr.Zero){
			return false;
		}
		return AiliaLLM.ailiaLLMSetQNNGraphSwitching(net, enable ? 1u : 0u) == AiliaLLM.AILIA_LLM_STATUS_SUCCESS;
	}

	/**
	 * \~japanese
	 * @brief Openの前にCPU、GPUまたはHTP（QNN）バックエンドを選択します。
	 * @param backend_idx GetBackendListで取得したバックエンドのインデックス。
	 * @return 成功した場合はtrue、失敗した場合はfalse。
	 * @details 未選択の場合、.qnnはHTPを自動選択します。明示的なCPU/GPU選択では.qnnを、HTP選択ではGGUFを拒否します。
	 *
	 * \~english
	 * @brief Selects a CPU, GPU, or HTP (QNN) backend before Open.
	 * @param backend_idx Backend index obtained from GetBackendList.
	 * @return True on success, or false on failure.
	 * @details Without a selection, .qnn selects HTP automatically. An explicit CPU/GPU selection rejects .qnn; an explicit HTP selection rejects GGUF.
	 */
	public bool SetBackend(uint backend_idx){
		if (net == IntPtr.Zero){
			return false;
		}
		return AiliaLLM.ailiaLLMSetBackend(net, backend_idx) == AiliaLLM.AILIA_LLM_STATUS_SUCCESS;
	}

	/**
	* \~japanese
	* @brief モデルファイルを開きます。
	* @param model_path    モデルファイルへのパス。
	* @param n_ctx         コンテキスト長（0でモデルのデフォルト）
	* @return
	*   成功した場合はtrue、失敗した場合はfalseを返す。
	*   
	* \~english
	* @brief   Open a model.
	* @param model_path    Path for model
    * @param n_ctx         Context length for model (0 is model default）
	* @return
	*   If this function is successful, it returns  true  , or  false  otherwise.
	*/
	public bool Open(string model_path, uint n_ctx = 0){
		if (net == IntPtr.Zero){
			return false;
		}

		int status = 0;
		
		status = AiliaLLM.ailiaLLMOpenModelFile(net, model_path, n_ctx);
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMOpenModelFile failed " + status);
			}
			return false;
		}

		return true;
	}

    /**
     * \~japanese
     * @brief MTPドラフトモデルを開き、生成をドラフト・本体検証経路に切り替えます。
     * @param model_path 対応するGemma 4 assistant GGUF、またはQNN本体用assistant .qnnへのパス。
     * @param n_draft ドラフトトークン数（1以上）。QNNでは最大3。
     * @return 成功した場合はtrue、失敗した場合はfalse。
     * @details Openの後、プロンプト設定前に一度呼び出します。CPU/GPU Gemma 4 GGUFとQNNのテキスト生成に対応します。
     *
     * \~english
     * @brief Opens an MTP assistant and enables draft/target verification decoding.
     * @param model_path Path to a matching Gemma 4 assistant GGUF, or assistant .qnn for a QNN target.
     * @param n_draft Number of draft tokens (at least 1). QNN supports up to 3.
     * @return True on success, or false on failure.
     * @details Call once after Open and before setting a prompt. Supports CPU/GPU Gemma 4 GGUF and QNN text generation.
     */
    public bool OpenMtpModel(string model_path, uint n_draft) {
        if (net == IntPtr.Zero) return false;
        int status = AiliaLLM.ailiaLLMOpenMtpModelFile(net, model_path, n_draft);
        if (status != 0 && logging) Debug.Log("ailiaLLMOpenMtpModelFile failed " + status);
        return status == AiliaLLM.AILIA_LLM_STATUS_SUCCESS;
    }

	/**
	* \~japanese
	* @brief マルチモーダルプロジェクタファイルを開きます。
	* @param mmproj_path    MMPROJ GGUFまたは自己完結ailia QNN projector（.qnn）へのパス。
	* @return
	*   成功した場合はtrue、失敗した場合はfalseを返す。
	* @details 画像入力（VLM）には画像対応、音声入力（ALM）には音声対応のprojectorが必要です。
	*   QNN projectorはAndroid arm64とWindows ARM64に対応します。
	*   
	* \~english
	* @brief   Open a multimodal projector file.
	* @param mmproj_path    Path to an MMPROJ GGUF or self-contained ailia QNN projector (.qnn)
	* @return
	*   If this function is successful, it returns  true  , or  false  otherwise.
	* @details Image input (VLM) requires a vision-capable projector, while audio input (ALM)
	*   requires an audio-capable projector. QNN projectors support Android arm64 and Windows ARM64.
	*/
	public bool OpenMultimodalProjector(string mmproj_path){
		if (net == IntPtr.Zero){
			return false;
		}

		int status = AiliaLLM.ailiaLLMOpenMultimodalProjectorFile(net, mmproj_path);
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMOpenMultimodalProjectorFile failed " + status);
			}
			return false;
		}

		return true;
	}

	/**
	* \~japanese
	* @brief マルチモーダル機能がサポートされているかを確認します。
	* @param vision_support 画像入力（VLM）をサポートしているか
	* @param audio_support 音声入力（ALM）をサポートしているか
	* @return
	*   成功した場合はtrue、失敗した場合はfalseを返す。
	*   
	* \~english
	* @brief Check if multimodal features are supported.
	* @param vision_support Whether image input (VLM) is supported
	* @param audio_support Whether audio input (ALM) is supported
	* @return
	*   If this function is successful, it returns  true  , or  false  otherwise.
	*/
	public bool GetMultimodalCapabilities(ref bool vision_support, ref bool audio_support){
		uint vision_uint = 0;
		uint audio_uint = 0;
		int status = AiliaLLM.ailiaLLMGetMultimodalCapabilities(net, ref vision_uint, ref audio_uint);
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMGetMultimodalCapabilities failed " + status);
			}
			return false;
		}
		vision_support = (vision_uint == 1);
		audio_support = (audio_uint == 1);
		return true;
	}

	/****************************************************************
	 * 開放する
	 */

	/**
	* \~japanese
	* @brief インスタンスを破棄します。
	* @details
	*   インスタンスを破棄し、初期化します。
	* @remark
	*   QNNを使用する場合は、Createを呼び出したスレッドで呼び出してください。
	*   QNN使用時に解放だけをUIスレッドなどの別スレッドへ移すと、その後、別のスレッドでQNNを使用する際に
	*   QnnDevice_create failed: code 14001が発生することがあります。
	*   
	*  \~english
	* @brief   Destroys instance
	* @details
	*   Destroys and initializes the instance.
	* @remark
	*   When using QNN, this method must be called on the same thread that called Create.
	*   When using QNN, moving only resource release to another thread, such as the UI thread, may cause
	*   QnnDevice_create failed: code 14001 when QNN is subsequently used on a different thread.
	*/
	public virtual void Close()
	{
		if (net != IntPtr.Zero){
			AiliaLLM.ailiaLLMDestroy(net);
			net = IntPtr.Zero;
		}
	}

	/**
	* \~japanese
	* @brief リソースを解放します。
	* @remark
	*   QNNを使用する場合は、Createを呼び出したスレッドで呼び出してください。
	*   QNN使用時は、ファイナライザーが同じスレッドでの実行を保証しないため、GCに頼らずCloseまたはDisposeで明示的に解放してください。
	*   
	*  \~english
	* @brief   Release resources.
	* @remark
	*   When using QNN, this method must be called on the same thread that called Create.
	*   When using QNN, explicitly call Close or Dispose instead of relying on garbage collection, because finalization does not guarantee execution on that thread.
	*/
	public virtual void Dispose()
	{
		Dispose(true);
	}

	protected virtual void Dispose(bool disposing)
	{
		if (disposing){
			// release managed resource
		}
		Close(); // release unmanaged resource
	}

	~AiliaLLMModel(){
		Dispose(false);
	}

	/****************************************************************
	 * チャット
	 */

	/**
	* \~japanese
	* @brief サンプリングパラメータを設定します。
    * @param top_k サンプリングする確率値の上位個数、デフォルト40
    * @param top_p サンプリングする確率値の範囲、デフォルト0.9（0.9〜1.0）
    * @param temp 温度パラメータ、デフォルト0.4
    * @param dist シード、デフォルト1234
	* @return
	*   成功した場合はtrue、失敗した場合はfalseを返す。
	*   
	* \~english
	* @brief Set the sampling parameter.
    * @param top_k Sampling probability value's top number, default 40
    * @param top_p Sampling probability value range, default 0.9 (0.9 to 1.0)
    * @param temp Temperature parameter, default 0.4
    * @param dist Seed, default 1234 
	* @return
	*   If this function is successful, it returns  true  , or  false  otherwise.
	*/
	public bool SetSamplingParam(uint top_k, float top_p, float temp, uint dist){
		int status = AiliaLLM.ailiaLLMSetSamplingParams(net, top_k, top_p, temp, dist);
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMSetSamplingParams failed " + status);
			}
			return false;
		}
		return true;
	}

	/**
	* \~japanese
	* @brief Thinking（推論過程の出力）を有効または無効にします。
	* @param enable trueで有効、falseで無効（デフォルト：無効）
	* @return
	*   成功した場合はtrue、失敗した場合はfalseを返す。
	* @details
	*   Thinkingモデル（Gemma4等）の推論過程の出力を制御します。SetPromptの前に実行する必要があります。
	*
	* \~english
	* @brief Enable or disable thinking (reasoning output).
	* @param enable true to enable, false to disable (default: disabled)
	* @return
	*   If this function is successful, it returns  true  , or  false  otherwise.
	* @details
	*   Controls whether thinking models (e.g. Gemma4) output their reasoning process.
	*   Must be called before SetPrompt.
	*/
	public bool SetThinking(bool enable){
		int status = AiliaLLM.ailiaLLMSetThinking(net, enable ? 1u : 0u);
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMSetThinking failed " + status);
			}
			return false;
		}
		return true;
	}

	/**
	* \~japanese
	* @brief プロンプトを設定します。
	* @param messages          プロンプトメッセージ。
	* @return
	*   成功した場合はtrue、失敗した場合はfalseを返す。
	*   
	* \~english
	* @brief Set prompt messages.
	* @param messages          Prompt messages
	* @return
	*   If this function is successful, it returns  true  , or  false  otherwise.
	*/
	public bool SetPrompt(List<AiliaLLMChatMessage> messages)
	{
		List<GCHandle> handle_list = new List<GCHandle>();
		int len = messages.Count;
		byte[][] role_text_list = new byte [len][];
		byte[][] conntent_text_list = new byte [len][];
		AiliaLLM.AILIAChatMessage [] message_list = new AiliaLLM.AILIAChatMessage[len];
		for (int i = 0; i< len; i++){
			AiliaLLM.AILIAChatMessage message = new AiliaLLM.AILIAChatMessage();

			role_text_list[i] = System.Text.Encoding.UTF8.GetBytes(messages[i].role+"\u0000");
			GCHandle role_handle = GCHandle.Alloc(role_text_list[i], GCHandleType.Pinned);
			IntPtr role_input = role_handle.AddrOfPinnedObject();

			conntent_text_list[i] = System.Text.Encoding.UTF8.GetBytes(messages[i].content+"\u0000");
			GCHandle content_handle = GCHandle.Alloc(conntent_text_list[i], GCHandleType.Pinned);
			IntPtr content_input = content_handle.AddrOfPinnedObject();

			message.role = role_input;
			message.content = content_input;
			message_list[i] = message;

			handle_list.Add(role_handle);
			handle_list.Add(content_handle);
		}

		int size = Marshal.SizeOf(typeof(AiliaLLM.AILIAChatMessage)) * message_list.Length;
		IntPtr ptr = Marshal.AllocHGlobal(size);

		int status = 0;

		try
		{
			for (int i = 0; i < message_list.Length; i++)
			{
				IntPtr offset = new IntPtr(ptr.ToInt64() + i * Marshal.SizeOf(typeof(AiliaLLM.AILIAChatMessage)));
				Marshal.StructureToPtr(message_list[i], offset, false);
			}

			status = AiliaLLM.ailiaLLMSetPrompt(net, ptr, (uint)len);
		}
		finally
		{
			Marshal.FreeHGlobal(ptr);
		}

		for (int i = 0; i < handle_list.Count; i++){
			handle_list[i].Free();
		}

		context_full = false;
		buf = new byte[0];
		before_text = "";

		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMSetPrompt failed " + status);
			}
			if (status == AiliaLLM.AILIA_LLM_STATUS_CONTEXT_FULL){
				context_full = true;
			}
			return false;
		}

		return true;
	}

    /**
     * \~japanese
     * @brief 構造化されたJSON形式の会話履歴を設定します。
     * @param messagesJson JSON形式の会話履歴。
     * @return 成功した場合はtrue、失敗した場合はfalse。
     * @details ツール使用時に必要です。メディア入力には対応projectorが必要です。
     *
     * \~english
     * @brief Sets structured JSON conversation history.
     * @param messagesJson Conversation history in JSON format.
     * @return True on success, or false on failure.
     * @details Required when using tools. Media inputs require a compatible projector.
     */
    public bool SetPromptJson(string messagesJson) {
        if (messagesJson == null) return false;
        var bytes = System.Text.Encoding.UTF8.GetBytes(messagesJson + "\u0000");
        var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        int status;
        try { status = AiliaLLM.ailiaLLMSetPromptJson(net, handle.AddrOfPinnedObject()); }
        finally { handle.Free(); }
        context_full = status == AiliaLLM.AILIA_LLM_STATUS_CONTEXT_FULL;
        if (status != 0) { if (logging) Debug.Log("SetPromptJson failed " + status); return false; }
        buf = new byte[0]; before_text = "";
        return true;
    }

    /**
     * \~japanese
     * @brief 差分テキストを収集せずに、保持されたassistant応答をJSONで取得します。
     * @return JSON形式のassistant応答。エラー時は空文字列。
     *
     * \~english
     * @brief Gets the buffered assistant response as JSON without collecting deltas.
     * @return Assistant response in JSON format, or an empty string on error.
     */
    public string GetResponseJson() {
        uint size = 0;
        int status = AiliaLLM.ailiaLLMGetResponseJsonSize(net, ref size);
        if (status != 0) { if (logging) Debug.Log("GetResponseJsonSize failed " + status); return ""; }
        var bytes = new byte[size];
        var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try { status = AiliaLLM.ailiaLLMGetResponseJson(net, handle.AddrOfPinnedObject(), size); }
        finally { handle.Free(); }
        if (status != 0) { if (logging) Debug.Log("GetResponseJson failed " + status); return ""; }
        return System.Text.Encoding.UTF8.GetString(bytes, 0, (int)size - 1);
    }

	/**
	 * \~japanese
	 * @brief 利用可能なツールをJSONで設定します。
	 * @param tools_json ツール定義のJSON。nullまたは空文字列でツールを無効にします。
	 * @return 成功した場合はtrue、失敗した場合はfalse。
	 *
	 * \~english
	 * @brief Sets the available tools in JSON format.
	 * @param tools_json Tool definitions in JSON. Null or an empty string disables tools.
	 * @return True on success, or false on failure.
	 */
	public bool SetTools(string tools_json)
	{
		int status = 0;
		if (string.IsNullOrEmpty(tools_json)){
			status = AiliaLLM.ailiaLLMSetTools(net, IntPtr.Zero);
		} else {
			byte[] tools_bytes = System.Text.Encoding.UTF8.GetBytes(tools_json + "\u0000");
			GCHandle tools_handle = GCHandle.Alloc(tools_bytes, GCHandleType.Pinned);
			status = AiliaLLM.ailiaLLMSetTools(net, tools_handle.AddrOfPinnedObject());
			tools_handle.Free();
		}
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMSetTools failed " + status);
			}
			return false;
		}
		return true;
	}

	/**
	* \~japanese
	* @brief マルチモーダルプロンプトを設定します。
	* @param messages          マルチモーダルプロンプトメッセージ。
	* @return
	*   成功した場合はtrue、失敗した場合はfalseを返す。
	*   
	* \~english
	* @brief Set multimodal prompt messages.
	* @param messages          Multimodal prompt messages
	* @return
	*   If this function is successful, it returns  true  , or  false  otherwise.
	*/
	public bool SetMultimodalPrompt(List<AiliaLLMMultimodalChatMessage> messages)
	{
		List<GCHandle> handle_list = new List<GCHandle>();
		int len = messages.Count;
		byte[][] role_text_list = new byte [len][];
		byte[][] content_text_list = new byte [len][];
		AiliaLLM.AILIALLMMultimodalChatMessage [] message_list = new AiliaLLM.AILIALLMMultimodalChatMessage[len];
		
		// Prepare media data arrays
		List<byte[][]> media_type_lists = new List<byte[][]>();
		List<byte[][]> media_path_lists = new List<byte[][]>();
		List<AiliaLLM.AILIALLMMediaData[]> media_data_arrays = new List<AiliaLLM.AILIALLMMediaData[]>();
		
		for (int i = 0; i < len; i++){
			AiliaLLM.AILIALLMMultimodalChatMessage message = new AiliaLLM.AILIALLMMultimodalChatMessage();

			// Set role and content
			role_text_list[i] = System.Text.Encoding.UTF8.GetBytes(messages[i].role+"\u0000");
			GCHandle role_handle = GCHandle.Alloc(role_text_list[i], GCHandleType.Pinned);
			IntPtr role_input = role_handle.AddrOfPinnedObject();

			content_text_list[i] = System.Text.Encoding.UTF8.GetBytes(messages[i].content+"\u0000");
			GCHandle content_handle = GCHandle.Alloc(content_text_list[i], GCHandleType.Pinned);
			IntPtr content_input = content_handle.AddrOfPinnedObject();

			message.role = role_input;
			message.content = content_input;

			handle_list.Add(role_handle);
			handle_list.Add(content_handle);

			// Handle media data
			if (messages[i].media_data != null && messages[i].media_data.Count > 0){
				int media_count = messages[i].media_data.Count;
				message.media_count = (uint)media_count;
				
				byte[][] media_type_list = new byte[media_count][];
				byte[][] media_path_list = new byte[media_count][];
				AiliaLLM.AILIALLMMediaData[] media_array = new AiliaLLM.AILIALLMMediaData[media_count];
				
				for (int j = 0; j < media_count; j++){
					AiliaLLM.AILIALLMMediaData media = new AiliaLLM.AILIALLMMediaData();
					
					// Media type
					media_type_list[j] = System.Text.Encoding.UTF8.GetBytes(messages[i].media_data[j].media_type+"\u0000");
					GCHandle type_handle = GCHandle.Alloc(media_type_list[j], GCHandleType.Pinned);
					media.media_type = type_handle.AddrOfPinnedObject();
					handle_list.Add(type_handle);
					
					// File path
					if (!string.IsNullOrEmpty(messages[i].media_data[j].file_path)){
						media_path_list[j] = System.Text.Encoding.UTF8.GetBytes(messages[i].media_data[j].file_path+"\u0000");
						GCHandle path_handle = GCHandle.Alloc(media_path_list[j], GCHandleType.Pinned);
						media.file_path = path_handle.AddrOfPinnedObject();
						handle_list.Add(path_handle);
					} else {
						media.file_path = IntPtr.Zero;
					}
					
					// Raw data
					if (messages[i].media_data[j].data != null && messages[i].media_data[j].data.Length > 0){
						GCHandle data_handle = GCHandle.Alloc(messages[i].media_data[j].data, GCHandleType.Pinned);
						media.data = data_handle.AddrOfPinnedObject();
						media.data_size = (uint)messages[i].media_data[j].data.Length;
						handle_list.Add(data_handle);
					} else {
						media.data = IntPtr.Zero;
						media.data_size = 0;
					}
					
					media.width = messages[i].media_data[j].width;
					media.height = messages[i].media_data[j].height;
					
					media_array[j] = media;
				}
				
				media_type_lists.Add(media_type_list);
				media_path_lists.Add(media_path_list);
				media_data_arrays.Add(media_array);
				
				// Allocate and set media_data pointer
				int media_size = Marshal.SizeOf(typeof(AiliaLLM.AILIALLMMediaData)) * media_count;
				IntPtr media_ptr = Marshal.AllocHGlobal(media_size);
				
				for (int j = 0; j < media_count; j++){
					IntPtr offset = new IntPtr(media_ptr.ToInt64() + j * Marshal.SizeOf(typeof(AiliaLLM.AILIALLMMediaData)));
					Marshal.StructureToPtr(media_array[j], offset, false);
				}
				
				message.media_data = media_ptr;
			} else {
				message.media_count = 0;
				message.media_data = IntPtr.Zero;
			}
			
			message_list[i] = message;
		}

		int size = Marshal.SizeOf(typeof(AiliaLLM.AILIALLMMultimodalChatMessage)) * message_list.Length;
		IntPtr ptr = Marshal.AllocHGlobal(size);

		int status = 0;

		try
		{
			for (int i = 0; i < message_list.Length; i++)
			{
				IntPtr offset = new IntPtr(ptr.ToInt64() + i * Marshal.SizeOf(typeof(AiliaLLM.AILIALLMMultimodalChatMessage)));
				Marshal.StructureToPtr(message_list[i], offset, false);
			}

			status = AiliaLLM.ailiaLLMSetMultimodalPrompt(net, ptr, (uint)len);
		}
		finally
		{
			// Free allocated memory
			Marshal.FreeHGlobal(ptr);
			for (int i = 0; i < message_list.Length; i++){
				if (message_list[i].media_data != IntPtr.Zero){
					Marshal.FreeHGlobal(message_list[i].media_data);
				}
			}
		}

		for (int i = 0; i < handle_list.Count; i++){
			handle_list[i].Free();
		}

		context_full = false;
		buf = new byte[0];
		before_text = "";

		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMSetMultimodalPrompt failed " + status);
			}
			if (status == AiliaLLM.AILIA_LLM_STATUS_CONTEXT_FULL){
				context_full = true;
			}
			return false;
		}

		return true;
	}

	/**
	* \~japanese
	* @brief 生成を実行します。
	* @param done    生成が終了したかどうか。
	* @return
	*   成功した場合はtrue、失敗した場合はfalseを返す。
	*   
	* \~english
	* @brief   Perform encode
	* @param done    Is done generation
	* @return
	*   If this function is successful, it returns array of tokens  , or  empty array  otherwise.
	*/
	public bool Generate(ref bool done)
	{
		uint done_uint = 0;
		int status = AiliaLLM.ailiaLLMGenerate(net, ref done_uint);
		context_full = false;
		done = (done_uint == 1);
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMGenerate failed " + status);
			}
			if (status == AiliaLLM.AILIA_LLM_STATUS_CONTEXT_FULL){
				context_full = true;
			}
			return false;
		}
		return true;
	}

	/**
	* \~japanese
	* @brief 生成結果のテキストを取得します。
	* @return
	*   テキストを返します。
	*   
	* \~english
	* @brief   Set prompt messages.
	* @return
	*   It returns  text.
	*/
	public string GetDeltaText()
	{
		uint len = 0;
		int status = AiliaLLM.ailiaLLMGetDeltaTextSize(net, ref len);
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMGetDeltaTextSize failed " + status);
			}
			return "";
		}
		byte[] text = new byte [len];
		GCHandle handle = GCHandle.Alloc(text, GCHandleType.Pinned);
		IntPtr output = handle.AddrOfPinnedObject();
		status = AiliaLLM.ailiaLLMGetDeltaText(net, output, len);
		handle.Free();
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMGetDeltaText failed " + status);
			}
			return "";
		}
		
		byte[] new_buf = new byte [buf.Length + len - 1];
		for (int i = 0; i < buf.Length; i++){
			new_buf[i] = buf[i];
		}
		for (int i = 0; i < len - 1; i++){ // NULLの削除
			new_buf[buf.Length + i] = text[i];
		}
		buf = new_buf;

		string decoded_text = System.Text.Encoding.UTF8.GetString(buf); // Unicode Decode Errorは発生しない
		string delta_text = "";
		if (decoded_text.Length > before_text.Length){
			delta_text = decoded_text.Substring(before_text.Length);
		}
		before_text = decoded_text;
		return delta_text;
	}

	/**
	* \~japanese
	* @brief コンテキスト長の上限に達したかどうかを取得します。
	* @return
	*   上限に達した場合はtrue、達していない場合はfalse。
	*
	* \~english
	* @brief   Check if the context length limit has been reached.
	* @return
	*   True if the limit is reached, false otherwise.
	*/
	public bool ContextFull()
	{
		return context_full;
	}

	/**
	* \~japanese
	* @brief プロンプトのトークンの数を取得します。
	* @return
	*   プロンプトのトークン数。失敗時は0。
	*
	* \~english
	* @brief   Gets the number of prompt tokens.
	* @return
	*   Number of prompt tokens. 0 if failed.
	*/
	public uint PromptTokenCount(){
		if (net == IntPtr.Zero){
			return 0;
		}
		uint count = 0;
		int status = AiliaLLM.ailiaLLMGetPromptTokenCount(net, ref count);
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMGetPromptTokenCount failed " + status);
			}
			return 0;
		}
		return count;
	}

	/**
	* \~japanese
	* @brief 生成したトークンの数を取得します。
	* @return
	*   生成したトークン数。失敗時は0。
	*
	* \~english
	* @brief   Gets the number of tokens generated.
	* @return
	*   Number of tokens generated. 0 if failed.
	*/
	public uint GeneratedTokenCount(){
		if (net == IntPtr.Zero){
			return 0;
		}
		uint count = 0;
		int status = AiliaLLM.ailiaLLMGetGeneratedTokenCount(net, ref count);
		if (status != 0){
			if (logging)
			{
				Debug.Log("ailiaLLMGetGeneratedTokenCount failed " + status);
			}
			return 0;
		}
		return count;
	}
}
} // namespace ailiaLLM
