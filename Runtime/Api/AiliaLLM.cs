/* ailia LLM Unity Plugin Native Interface */
/* Copyright 2024 AXELL CORPORATION */

using UnityEngine;
using System.Collections;
using System.IO;
using System;
using System.Runtime.InteropServices;

namespace ailiaLLM{
public class AiliaLLM
{
    /* Native Binary 定義 */

    #if (UNITY_IPHONE && !UNITY_EDITOR) || (UNITY_WEBGL && !UNITY_EDITOR)
        public const String LIBRARY_NAME="__Internal";
    #else
        #if (UNITY_ANDROID && !UNITY_EDITOR) || (UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX)
            public const String LIBRARY_NAME="ailia_llm";
        #else
            public const String LIBRARY_NAME="ailia_llm";
        #endif
    #endif

    /****************************************************************
    * ライブラリ状態定義
    **/

    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_SUCCESS
    * @brief 成功
    *
    * \~english
    * @def AILIA_LLM_STATUS_SUCCESS
    * @brief Successful
    */
    public const int AILIA_LLM_STATUS_SUCCESS = (0);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_INVALID_ARGUMENT
    * @brief 引数が不正
    * @remark API呼び出し時の引数を確認してください。
    *
    * \~english
    * @def AILIA_LLM_STATUS_INVALID_ARGUMENT
    * @brief Incorrect argument
    * @remark Please check argument of called API.
    */
    public const int AILIA_LLM_STATUS_INVALID_ARGUMENT = (-1);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_ERROR_FILE_API
    * @brief ファイルアクセスに失敗した
    * @remark 指定したパスのファイルが存在するか、権限を確認してください。
    *
    * \~english
    * @def AILIA_LLM_STATUS_ERROR_FILE_API
    * @brief File access failed.
    * @remark Please check file is exist or not, and check access permission.
    */
    public const int AILIA_LLM_STATUS_ERROR_FILE_API = (-2);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_INVALID_VERSION
    * @brief 構造体バージョンが不正
    * @remark API呼び出し時に指定した構造体バージョンを確認し、正しい構造体バージョンを指定してください。
    *
    * \~english
    * @def AILIA_LLM_STATUS_INVALID_VERSION
    * @brief Incorrect struct version
    * @remark Please check struct version that passed with API and please pass correct struct version.
    */
    public const int AILIA_LLM_STATUS_INVALID_VERSION = (-3);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_BROKEN
    * @brief 壊れたファイルが渡された
    * @remark モデルファイルが破損していないかを確認し、正常なモデルを渡してください。
    *
    * \~english
    * @def AILIA_LLM_STATUS_BROKEN
    * @brief A corrupt file was passed.
    * @remark Please check model file are correct or not, and please pass correct model.
    */
    public const int AILIA_LLM_STATUS_BROKEN = (-4);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_MEMORY_INSUFFICIENT
    * @brief メモリが不足している
    * @remark メインメモリやVRAMの空き容量を確保してからAPIを呼び出してください。
    *
    * \~english
    * @def AILIA_LLM_STATUS_MEMORY_INSUFFICIENT
    * @brief Insufficient memory
    * @remark Please check usage of main memory and VRAM. And please call API after free memory.
    */
    public const int AILIA_LLM_STATUS_MEMORY_INSUFFICIENT = (-5);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_THREAD_ERROR
    * @brief スレッドの作成に失敗した
    * @remark スレッド数などシステムリソースを確認し、リソースを開放してからAPIを呼び出してください。
    *
    * \~english
    * @def AILIA_LLM_STATUS_THREAD_ERROR
    * @brief Thread creation failed.
    * @remark Please check usage of system resource = (e.g. thread). And please call API after release system  resources.
    */
    public const int AILIA_LLM_STATUS_THREAD_ERROR = (-6);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_INVALID_STATE
    * @brief 内部状態が不正
    * @remark APIドキュメントを確認し、呼び出し手順が正しいかどうかを確認してください。
    *
    * \~english
    * @def AILIA_LLM_STATUS_INVALID_STATE
    * @brief The internal status is incorrect.
    * @remark Please check API document and API call steps.
    */
    public const int AILIA_LLM_STATUS_INVALID_STATE = (-7);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_CONTEXT_FULL
    * @brief コンテキスト長を超えました
    * @remark SetPromptに与えるコンテキスト長を削減してください。
    *
    * \~english
    * @def AILIA_LLM_STATUS_CONTEXT_FULL
    * @brief Exceeded the context length.
    * @remark Please reduce the context length given to SetPrompt.
    */
    public const int AILIA_LLM_STATUS_CONTEXT_FULL = (-8);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_ERROR_BUFFER_API
    * @brief バッファの読み込みに失敗した
    * @remark バッファの形式やサイズが正しいことを確認してください。
    *
    * \~english
    * @def AILIA_LLM_STATUS_ERROR_BUFFER_API
    * @brief Buffer read failed.
    * @remark Please check that the buffer format and size are correct.
    */
    public const int AILIA_LLM_STATUS_ERROR_BUFFER_API = (-9);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_PARSE_ERROR
    * @brief 生成テキストの解析に失敗した
    * @remark モデルの出力がチャットテンプレートのツール呼び出し構文と一致しませんでした。生成時と同じツール定義とThinking設定で解析しているか確認してください。
    *
    * \~english
    * @def AILIA_LLM_STATUS_PARSE_ERROR
    * @brief Failed to parse the generated text.
    * @remark The model output did not match the tool call syntax of the chat template. Please check that the same tool definitions and thinking setting as used for the generation are set.
    */
    public const int AILIA_LLM_STATUS_PARSE_ERROR = (-10);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_UNIMPLEMENTED
    * @brief 未実装
    * @remark
    * 指定した環境では未実装な機能が呼び出されました。エラー内容をドキュメント記載のサポート窓口までお問い合わせください。
    *
    * \~english
    * @def AILIA_LLM_STATUS_UNIMPLEMENTED
    * @brief Unimplemented error
    * @remark The called API are not available on current environment. Please contact support desk that described on
    * document.
    */
    public const int AILIA_LLM_STATUS_UNIMPLEMENTED = (-15);
    /**
    * \~japanese
    * @def AILIA_LLM_STATUS_OTHER_ERROR
    * @brief 不明なエラー
    * @remark その他のエラーが発生しました。
    *
    * \~english
    * @def AILIA_LLM_STATUS_OTHER_ERROR
    * @brief Unknown error
    * @remark The misc error has been occurred.
    */
    public const int AILIA_LLM_STATUS_OTHER_ERROR = (-128);

    /****************************************************************
    * チャットメッセージ
    **/
    [StructLayout(LayoutKind.Sequential)]
    public class AILIAChatMessage {
        /**
        * @brief Represent the role. (system, user, assistant)
        */
        public IntPtr role;
        /**
        * @brief Represent the content of the message.
        */
        public IntPtr content;
    }

    /****************************************************************
    * マルチモーダル画像/音声データ
    **/
    
    /**
    * \~japanese
    * @brief マルチモーダル用のメディアデータ構造体
    * \~english
    * @brief Media data structure for multimodal processing
    */
    [StructLayout(LayoutKind.Sequential)]
    public class AILIALLMMediaData {
        /**
        * @brief Media type (image, audio)
        */
        public IntPtr media_type;
        /**
        * @brief Path to the media file
        */
        public IntPtr file_path;
        /**
        * @brief Optional: Raw media data (alternative to file_path)
        */
        public IntPtr data;
        /**
        * @brief Size of the raw data (used with data parameter)
        */
        public uint data_size;
        /**
        * @brief Width for raw RGB images; use 0 for encoded image/audio data.
        */
        public uint width;
        /**
        * @brief Height for raw RGB images; use 0 for encoded image/audio data.
        */
        public uint height;
    }

    /**
    * \~japanese
    * @brief マルチモーダル対応チャットメッセージ
    * \~english
    * @brief Multimodal chat message with media attachments
    */
    [StructLayout(LayoutKind.Sequential)]
    public class AILIALLMMultimodalChatMessage {
        /**
        * @brief Represent the role. (system, user, assistant)
        */
        public IntPtr role;
        /**
        * @brief Represent the content of the message. Use <__media__> placeholder for media.
        */
        public IntPtr content;
        /**
        * @brief Array of media data (images, audio) referenced by <__media__> markers
        */
        public IntPtr media_data;
        /**
        * @brief Number of media items in media_data array
        */
        public uint media_count;
    }

    /**
    * \~japanese
    * @brief LLMオブジェクトを作成します。
    * @param llm LLMオブジェクトポインタへのポインタ
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   LLMオブジェクトを作成します。
    * @remark
    *   QNNを使用する場合は、この関数を呼び出したスレッドでailiaLLMDestroyを呼び出してLLMオブジェクトを破棄してください。
    *
    * \~english
    * @brief Creates a LLM instance.
    * @param llm A pointer to the LLM instance pointer
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   Creates a LLM instance.
    * @remark
    *   When using QNN, the LLM instance must be destroyed by calling ailiaLLMDestroy on the same thread that called this function.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMCreate(ref IntPtr llm);

    /**
    * \~japanese
    * @brief モデルファイルを読み込みます。
    * @param llm LLMオブジェクトポインタへのポインタ
    * @param path GGUFまたはQNNパッケージのパス
    * @param n_ctx コンテキスト長（0でモデルのデフォルト）
    * @return
    *   成功した場合は \ref AILIA_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   バックエンド未選択ならGGUFはCPU/GPU、.qnnはHTPを自動選択します。
    *   明示選択したバックエンドと異なるモデル形式は拒否します。
    *
    * \~english
    * @brief Open model file.
    * @param llm A pointer to the LLM instance pointer
    * @param path Path for a GGUF model or QNN package
    * @param n_ctx Context length for model (0 is model default）
    * @return
    *   If this function is successful, it returns  \ref AILIA_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   Without an explicit backend selection, GGUF selects CPU/GPU and .qnn
    *   selects HTP. A model format mismatching an explicit selection is rejected.
    */
    #if (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
        [DllImport(LIBRARY_NAME, EntryPoint = "ailiaLLMOpenModelFileW", CharSet=CharSet.Unicode)]
        public static extern int ailiaLLMOpenModelFile(IntPtr llm, string path, uint n_ctx);
    #else
        [DllImport(LIBRARY_NAME, EntryPoint = "ailiaLLMOpenModelFileA", CharSet=CharSet.Ansi)]
        public static extern int ailiaLLMOpenModelFile(IntPtr llm, string path, uint n_ctx);
    #endif

    /**
    * \~japanese
    * @brief MTPドラフトモデルを開き、生成をドラフト・本体検証経路に切り替えます。
    * @param llm LLMオブジェクト
    * @param path 対応するGemma 4 assistant GGUF、またはQNN本体用assistant .qnnのパス
    * @param n_draft ドラフトトークン数（1以上）。QNNでは最大3。
    * @details 本体を開いた後、プロンプト設定前に一度呼び出します。
    * CPU/GPU Gemma 4 GGUFとQNNのテキスト生成に対応します。
    * 指定数のドラフトと本体の1トークンを合わせて検証します。
    * \~english
    * @brief Open an MTP assistant and enable draft/target verification decoding.
    * @param llm LLM instance
    * @param path Path to a matching Gemma 4 assistant GGUF, or assistant .qnn for a QNN target
    * @param n_draft Number of draft tokens (at least 1). QNN supports up to 3.
    * @details Call once after opening the target and before setting a prompt.
    * Supports text generation with CPU/GPU Gemma 4 GGUF and QNN models.
    * Verify the requested draft tokens together with one target token.
    */
    #if (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
        [DllImport(LIBRARY_NAME, EntryPoint = "ailiaLLMOpenMtpModelFileW", CharSet=CharSet.Unicode)]
        public static extern int ailiaLLMOpenMtpModelFile(IntPtr llm, string path, uint n_draft);
    #else
        [DllImport(LIBRARY_NAME, EntryPoint = "ailiaLLMOpenMtpModelFileA", CharSet=CharSet.Ansi)]
        public static extern int ailiaLLMOpenMtpModelFile(IntPtr llm, string path, uint n_draft);
    #endif

    /**
    * \~japanese
    * @brief サンプリングのパラメータを設定します。
    * @param llm LLMオブジェクトポインタへのポインタ
    * @param top_k サンプリングする確率値の上位個数、デフォルト40
    * @param top_p サンプリングする確率値の範囲、デフォルト0.9（0.9〜1.0）
    * @param temp 温度パラメータ、デフォルト0.4
    * @param dist シード、デフォルト1234
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   LLMのサンプリングの設定を行います。ailiaLLMSetPromptの前に実行する必要があります。
    *
    * \~english
    * @brief Set the sampling parameter.
    * @param llm A pointer to the LLM instance pointer
    * @param top_k Sampling probability value's top number, default 40
    * @param top_p Sampling probability value range, default 0.9 (0.9 to 1.0)
    * @param temp Temperature parameter, default 0.4
    * @param dist Seed, default 1234 
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *  Set LLM sampling parameters. Must be run before ailiaLLMSetPrompt. 
    */
     [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMSetSamplingParams(IntPtr llm, uint top_k, float top_p, float temp, uint dist);

    /**
    * \~japanese
    * @brief Thinking（推論過程の出力）を有効または無効にします。
    * @param llm LLMオブジェクトポインタへのポインタ
    * @param enable 0で無効、0以外で有効（デフォルト：無効）
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   Thinkingモデル（Gemma4等）の推論過程の出力を制御します。ailiaLLMSetPromptの前に実行する必要があります。
    *
    * \~english
    * @brief Enable or disable thinking (reasoning output).
    * @param llm A pointer to the LLM instance pointer
    * @param enable 0 to disable, non-zero to enable (default: disabled)
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   Controls whether thinking models (e.g. Gemma4) output their reasoning process.
    *   Must be called before ailiaLLMSetPrompt.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMSetThinking(IntPtr llm, uint enable);

    /**
    * \~japanese
    * @brief ツール（関数）の定義を設定します。
    * @param llm LLMオブジェクトポインタ
    * @param tools_json OpenAI互換のツール定義JSON配列（UTF-8、NULL終端）。IntPtr.Zeroで解除します。
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   OpenAI Chat Completions APIのtoolsパラメータと同じ形式でツールを定義します。
    *   設定したツールは次回のailiaLLMSetPrompt時にチャットテンプレート経由でプロンプトへ展開され、
    *   出力はツール呼び出し構文のgrammarで制約されます。生の出力はailiaLLMGetResponseJsonで構造化できます。
    *   ツール設定中、role "assistant" のcontentは生の出力、role "tool" のcontentはツールの実行結果として解釈されます。
    *   ツール設定中は従来のプロンプトAPIを拒否します。SetPromptJson/GetResponseJsonを使用してください。
    *
    * \~english
    * @brief Set the tool (function) definitions.
    * @param llm A LLM instance pointer
    * @param tools_json OpenAI-compatible JSON array of tool definitions (UTF-8, null terminated). IntPtr.Zero clears the tools.
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   Tools are defined in the same format as the tools parameter of the OpenAI Chat Completions API.
    *   They are rendered into the prompt through the chat template on the next ailiaLLMSetPrompt,
    *   and the output is constrained by a grammar for the tool call syntax. Parse the raw output with ailiaLLMGetResponseJson.
    *   While tools are set, the content of role "assistant" is the raw output and the content of role "tool" is the tool result.
    *   Legacy prompt APIs reject tool use. Use SetPromptJson/GetResponseJson instead.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMSetTools(IntPtr llm, IntPtr tools_json);

    /**
    * \~japanese
    * @brief プロンプトを設定します。
    * @param llm LLMオブジェクトポインタへのポインタ
    * @param message メッセージの配列
    * @param message_cnt メッセージの数
    * @return
    *   成功した場合は \ref AILIA_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   LLMに問い合わせるプロンプトを設定します。
    *   ChatHistoryもmessageに含めてください。
    *
    * \~english
    * @brief Set the prompt.
    * @param llm A pointer to the LLM instance pointer
    * @param message Array of messages
    * @param message_cnt Number of messages
    * @return
    *   If this function is successful, it returns  \ref AILIA_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   Set the prompt to query the LLM.
    *   Please include ChatHistory in the message as well.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMSetPrompt(IntPtr llm, IntPtr messages, uint messages_len);

    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMSetPromptJson(IntPtr llm, IntPtr messages_json);
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetResponseJsonSize(IntPtr llm, ref uint size);
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetResponseJson(IntPtr llm, IntPtr json, uint size);

    /**
    * \~japanese
    * @brief 生成を行います。
    * @param llm LLMオブジェクトポインタ
    * @param done 生成が完了したか
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   デコードした結果はailiaLLMGetDeltaText APIで取得します。
    *   ailiaLLMGenerateを呼び出すたびに1トークンずつデコードします。
    *   doneは0か1を取ります。doneが1の場合、生成完了となります。
    *
    * \~english
    * @brief Perform generate
    * @param llm A LLM instance pointer
    * @param done Generation complete?
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   The decoded result is obtained through the ailiaLLMGetDeltaText API.
    *   Each call to ailiaLLMGenerate decodes one token at a time.
    *   The value of done is 0 or 1. If done is 1, the generation is complete.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGenerate(IntPtr llm, ref uint done);

    /**
    * \~japanese
    * @brief テキストの長さを取得します。(NULL文字含む)
    * @param llm   LLMオブジェクトポインタ
    * @param len  テキストの長さ
    * @return
    *   成功した場合は \ref AILIA_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    *
    * \~english
    * @brief Gets the size of text. (Include null)
    * @param llm   A LLM instance pointer
    * @param len  The length of text
    * @return
    *   If this function is successful, it returns  \ref AILIA_STATUS_SUCCESS , or an error code otherwise.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetDeltaTextSize(IntPtr llm, ref uint len);

    /**
    * \~japanese
    * @brief テキストを取得します。
    * @param llm   LLMオブジェクトポインタ
    * @param text  テキスト(UTF8)
    * @param len バッファサイズ
    * @return
    *   成功した場合は \ref AILIA_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   ailiaLLMGenerate() を一度も実行していない場合は \ref AILIA_STATUS_INVALID_STATE が返ります。
    *
    * \~english
    * @brief Gets the decoded text.
    * @param llm   A LLM instance pointer
    * @param text  Text(UTF8)
    * @param len  Buffer size
    * @return
    *   If this function is successful, it returns  \ref AILIA_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   If  ailiaLLMGenerate()  is not run at all, the function returns  \ref AILIA_STATUS_INVALID_STATE .
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetDeltaText(IntPtr llm, IntPtr text, uint len);

    /**
    * \~japanese
    * @brief トークンの数を取得します。
    * @param llm   LLMオブジェクトポインタ
    * @param cnt   トークンの数
    * @param text  テキスト(UTF8)
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    *
    * \~english
    * @brief Gets the count of token.
    * @param llm   A LLM instance pointer
    * @param cnt   The count of token
    * @param text  Text(UTF8)
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetTokenCount(IntPtr llm, ref uint cnt, IntPtr text);

    /**
    * \~japanese
    * @brief プロンプトトークンの数を取得します。
    * @param llm   LLMオブジェクトポインタ
    * @param cnt   プロンプトトークンの数
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   ailiaLLMSetPromptを呼び出した後に呼び出し可能です。
    *
    * \~english
    * @brief Gets the count of prompt token.
    * @param llm   A LLM instance pointer
    * @param cnt   The count of prompt token
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   It can be called after calling ailiaLLMSetPrompt.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetPromptTokenCount(IntPtr llm, ref uint cnt);

    /**
    * \~japanese
    * @brief 生成したトークンの数を取得します。
    * @param llm   LLMオブジェクトポインタ
    * @param cnt   生成したトークンの数
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   ailiaLLMGenerateを呼び出した後に呼び出し可能です。
    *
    * \~english
    * @brief Gets the count of prompt token.
    * @param llm   A LLM instance pointer
    * @param cnt   The count of generated token
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   It can be called after calling ailiaLLMGenerate.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetGeneratedTokenCount(IntPtr llm, ref uint cnt);

    /**
    * \~japanese
    * @brief コンテキストの長さを取得します。
    * @param llm   LLMオブジェクトポインタ
    * @param context_size  コンテキストの長さ
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    *
    * \~english
    * @brief Gets the size of context.
    * @param llm   A LLM instance pointer
    * @param context_size  The length of context
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetContextSize(IntPtr llm, ref uint context_size);

    /****************************************************************
    * マルチモーダル LLM API
    **/

    /**
    * \~japanese
    * @brief マルチモーダルプロジェクタファイルを読み込みます。
    * @param llm LLMオブジェクトポインタ
    * @param mmproj_path MMPROJ GGUFまたは自己完結ailia QNN projector（.qnn）のパス
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   マルチモーダル機能を使用するには、先にailiaLLMOpenModelFileでテキストモデルを読み込み、
    *   その後でこの関数でマルチモーダルプロジェクタを読み込む必要があります。
    *   画像入力（VLM）には画像対応、音声入力（ALM）には音声対応のprojectorが必要です。
    *   QNN projectorはAndroid arm64とWindows ARM64に対応します。
    *
    * \~english
    * @brief Load multimodal projector file.
    * @param llm A LLM instance pointer
    * @param mmproj_path Path to an MMPROJ GGUF or self-contained ailia QNN projector (.qnn)
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   To use multimodal features, you must first load the text model with ailiaLLMOpenModelFile,
    *   then load the multimodal projector with this function.
    *   Image input (VLM) requires a vision-capable projector, while audio input (ALM)
    *   requires an audio-capable projector. QNN projectors support Android arm64 and Windows ARM64.
    */
    #if (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
        [DllImport(LIBRARY_NAME, EntryPoint = "ailiaLLMOpenMultimodalProjectorFileW", CharSet=CharSet.Unicode)]
        public static extern int ailiaLLMOpenMultimodalProjectorFile(IntPtr llm, string mmproj_path);
    #else
        [DllImport(LIBRARY_NAME, EntryPoint = "ailiaLLMOpenMultimodalProjectorFileA", CharSet=CharSet.Ansi)]
        public static extern int ailiaLLMOpenMultimodalProjectorFile(IntPtr llm, string mmproj_path);
    #endif

    /**
    * \~japanese
    * @brief マルチモーダル機能がサポートされているかを確認します。
    * @param llm LLMオブジェクトポインタ
    * @param vision_support 画像入力（VLM）をサポートしているか
    * @param audio_support 音声入力（ALM）をサポートしているか
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   ailiaLLMOpenMultimodalProjectorFileの後に呼び出し可能です。
    *
    * \~english
    * @brief Check if multimodal features are supported.
    * @param llm A LLM instance pointer
    * @param vision_support Whether image input (VLM) is supported
    * @param audio_support Whether audio input (ALM) is supported
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   Can be called after ailiaLLMOpenMultimodalProjectorFile.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetMultimodalCapabilities(IntPtr llm, ref uint vision_support, ref uint audio_support);

    /**
    * \~japanese
    * @brief マルチモーダルプロンプトを設定します。
    * @param llm LLMオブジェクトポインタ
    * @param message マルチモーダルメッセージの配列
    * @param message_cnt メッセージの数
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    * @details
    *   マルチモーダル対応のプロンプトを設定します。メッセージのcontentに<__media__>プレースホルダーを含め、
    *   対応するメディアデータをmedia_dataに設定してください。
    *   例: "この画像について説明してください: <__media__>"
    *
    * \~english
    * @brief Set multimodal prompt.
    * @param llm A LLM instance pointer
    * @param message Array of multimodal messages
    * @param message_cnt Number of messages
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    * @details
    *   Set multimodal prompt. Include <__media__> placeholders in message content,
    *   and set corresponding media data in media_data.
    *   Example: "Describe this image: <__media__>"
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMSetMultimodalPrompt(IntPtr llm, IntPtr messages, uint messages_len);

    /**
    * \~japanese
    * @brief 利用可能な計算環境(GPU, CPU, HTP (QNN))の数を取得します
    * @param env_count 計算環境情報の数の格納先
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    *
    * \~english
    * @brief Gets the number of available computational environments (GPU, CPU, HTP (QNN)).
    * @param env_count The storage location of the number of computational environment information
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetBackendCount(ref uint env_count);

    /**
    * \~japanese
    * @brief 計算環境の一覧を取得します
    * @param env 計算環境情報の格納先(AILIANetworkインスタンスを破棄するまで有効)
    * @param env_idx 計算環境情報のインデックス(0～ ailiaLLMGetBackendCount() -1)
    * @return
    *   成功した場合は \ref AILIA_LLM_STATUS_SUCCESS 、そうでなければエラーコードを返す。
    *
    * \~english
    * @brief Gets the list of computational environments.
    * @param env The storage location of the computational environment information (valid until the AILIANetwork instance
    * is destroyed)
    * @param env_idx The index of the computational environment information (0 to  ailiaLLMGetBackendCount() -1)
    * @return
    *   If this function is successful, it returns  \ref AILIA_LLM_STATUS_SUCCESS , or an error code otherwise.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetBackendName(ref IntPtr env, uint env_idx);

    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetBackendDeviceName(ref IntPtr name, uint env_idx);

    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMSetBackend(IntPtr llm, uint backend_idx);

    /**
    * \~japanese
    * @brief モデルを開く前にCPUスレッド数を設定します。
    * @param llm LLMインスタンス
    * @param n_threads スレッド数（0は自動設定）。
    * @return 成功時はAILIA_LLM_STATUS_SUCCESS。モデルを開いた後はAILIA_LLM_STATUS_INVALID_STATE。
    * @details 未指定の場合も0として扱います。Androidでは高効率コア（高性能側のbig/prime）の数を使用します。
    * 取得できない場合は既存のコア数判定を使用します。本体のDecode/Prefill、assistant、VLM/ALMのCPU推論スレッド数に同じ値を使用します。
    *
    * \~english
    * @brief Sets the CPU thread count before opening the model.
    * @param llm LLM instance
    * @param n_threads Thread count (0 selects automatically).
    * @return AILIA_LLM_STATUS_SUCCESS on success, or AILIA_LLM_STATUS_INVALID_STATE after a model is opened.
    * @details The default is 0 when this API is not called. On Android, automatic selection uses the number of performance (big/prime) cores.
    * If topology is unavailable, the existing core-count heuristic is used. Target decode/prefill, assistant and VLM/ALM CPU inference threads share this value.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMSetNumThreads(IntPtr llm, uint n_threads);

    public const uint AILIA_LLM_MEMORY_MODE_DEFAULT = 0;
    public const uint AILIA_LLM_MEMORY_MODE_LOW = 1;

    /**
    * \~japanese
    * @brief メモリモードを設定します。
    * @param llm LLMインスタンス
    * @param mode AILIA_LLM_MEMORY_MODE_DEFAULT（既定）または AILIA_LLM_MEMORY_MODE_LOW
    * @return 成功時はAILIA_LLM_STATUS_SUCCESS。モデルを開いた後はAILIA_LLM_STATUS_INVALID_STATE。
    * @details ailiaLLMCreate の後、ailiaLLMOpenModelFile の前に呼び出してください。
    *
    * \~english
    * @brief Sets the memory mode.
    * @param llm LLM instance
    * @param mode AILIA_LLM_MEMORY_MODE_DEFAULT (default) or AILIA_LLM_MEMORY_MODE_LOW
    * @return AILIA_LLM_STATUS_SUCCESS on success, or AILIA_LLM_STATUS_INVALID_STATE after opening.
    * @details Call this method after ailiaLLMCreate and before ailiaLLMOpenModelFile.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMSetMemoryMode(IntPtr llm, uint mode);

    /**
    * \~japanese
    * @brief QNNの省メモリGraphSwitchingを設定します。既定値は無効です。
    * @param llm LLMインスタンス
    * @param enabled 0: 無効、1: 有効
    * @return 成功時はAILIA_LLM_STATUS_SUCCESS。モデルを開いた後はAILIA_LLM_STATUS_INVALID_STATE。
    * @details Create後、モデルを開く前に呼び出してください。LLM、MTP、画像・音声グラフに適用します。
    * 無効時（既定値）はコンテキストを保持して速度を優先します。MTPを使用する場合はMTPを開く時点でLLM・MTPのコンテキストを、使用しない場合は最初の生成時または画像・音声の読み込み前にLLMのコンテキストを読み込みます。
    * 有効時はコンテキストを必要時に読み込み、画像・音声とLLMの切り替え時に解放することでメモリ使用量を削減しますが、再ロードにより処理時間が増える場合があります。
    * 画像・音声のコンテキストは、どちらの場合も初回使用時に読み込みます。
    * メモリに余裕がない端末（SM8475のVLMなど）では有効にしてください。
    * QNNが使用できない環境で有効化を指定した場合はAILIA_LLM_STATUS_UNIMPLEMENTEDを返します。
    * 無効化はQNN非対応環境でも成功します。
    *
    * \~english
    * @brief Configures QNN low-memory graph switching; disabled by default.
    * @param llm LLM instance
    * @param enabled 0: disabled, 1: enabled
    * @return SUCCESS, INVALID_ARGUMENT, INVALID_STATE after model open, or UNIMPLEMENTED when enabling without QNN.
    * @details Call after Create and before opening a model. Applies to LLM, MTP, vision and audio graphs.
    * When disabled (default), contexts are retained to prioritize speed. The LLM context is
    * loaded with the MTP context when the MTP model is opened, or otherwise on the first
    * generation or before the first vision or audio input. When enabled, contexts are loaded when
    * needed and released when switching between media and the LLM to reduce memory usage,
    * but reloading may increase processing time. In both modes, vision and audio contexts
    * are loaded on first use. Enable this on devices with limited memory (e.g. VLM on SM8475).
    * Disabling succeeds even when QNN is unavailable.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMSetQNNGraphSwitching(IntPtr llm, uint enabled);

    /**
    * \~japanese
    * @brief LLMオブジェクトを破棄します。
    * @param llm LLMオブジェクトポインタ
    * @remark
    *   QNNを使用する場合は、ailiaLLMCreateを呼び出したスレッドで呼び出してください。
    *   QNN使用時に解放だけをUIスレッドなどの別スレッドへ移すと、その後、別のスレッドでQNNを使用する際に
    *   QnnDevice_create failed: code 14001が発生することがあります。
    *
    * \~english
    * @brief It destroys the LLM instance.
    * @param llm A LLM instance pointer
    * @remark
    *   When using QNN, this function must be called on the same thread that called ailiaLLMCreate.
    *   When using QNN, moving only the release operation to another thread, such as the UI thread, may cause
    *   QnnDevice_create failed: code 14001 when QNN is subsequently used on a different thread.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern void ailiaLLMDestroy(IntPtr llm);
    /**
    * \~japanese
    * @brief デバイスのQNN成果物名（例: "sm8475"）を取得します。
    * @param model_name ライブラリが所有する文字列へのポインタ。解放しないでください。
    * @return QNN非対応時はUNIMPLEMENTED、未対応デバイスではOTHER_ERRORを返します。
    * @details QNNはAndroid arm64とWindows ARM64に対応します。
    *
    * \~english
    * @brief Gets the device QNN artifact stem (for example, "sm8475") without a model.
    * @param model_name Pointer to a library-owned string; do not free it.
    * @return UNIMPLEMENTED when QNN is unavailable, or OTHER_ERROR for unsupported devices.
    * @details QNN is supported on Android arm64 and Windows ARM64.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetQNNModelName(ref IntPtr model_name);
    /**
    * \~japanese
    * @brief デバイスの NPU モデル識別名（例: "sm8475"、"mt6991"）を取得します。
    * @param model_name ライブラリが所有する文字列へのポインタ。解放しないでください。
    *
    * \~english
    * @brief Gets the device's QNN or Neuron model identifier.
    * @param model_name Pointer to a library-owned string; do not free it.
    */
    [DllImport(LIBRARY_NAME)]
    public static extern int ailiaLLMGetModelName(ref IntPtr model_name);
    /**
    * \~japanese
    * @brief モデルのエラー詳細をUTF-8文字列で取得します。返された文字列は解放しないでください。
    * @param llm LLMオブジェクトポインタ
    * @return ライブラリが所有するUTF-8文字列へのポインタ
    *
    * \~english
    * @brief Gets the model's error detail as a library-owned UTF-8 string; do not free it.
    * @param llm An LLM instance pointer
    * @return Pointer to a library-owned UTF-8 string
    */
    [DllImport(LIBRARY_NAME)]
    public static extern IntPtr ailiaLLMGetErrorDetail(IntPtr llm);
}
} // namespace ailiaLLM
