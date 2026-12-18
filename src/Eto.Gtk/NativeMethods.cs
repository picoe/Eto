
using GLib;
using Gdk;

namespace Eto.GtkSharp
{
	static class NativeMethods
	{
#if GTK2
		const string ver = "2.0";
#elif GTK3
		const string ver = "3";
#endif

		public enum FcSetName : int
		{
		    FcSetSystem = 0,
	    	FcSetApplication = 1
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct FcFontSet
		{
	    	public int		nfont;
	    	public int		sfont;
	    	public IntPtr	fonts;
		}
		
		public enum WebKitUserContentInjectedFrames : int
		{
			WEBKIT_USER_CONTENT_INJECT_ALL_FRAMES = 0,
			WEBKIT_USER_CONTENT_INJECT_TOP_FRAME = 1
		}
		
		public enum WebKitUserScriptInjectionTime : int
		{
			WEBKIT_USER_SCRIPT_INJECT_AT_DOCUMENT_START = 0,
			WEBKIT_USER_SCRIPT_INJECT_AT_DOCUMENT_END = 1
		}
		
		// GdkAnchorHints / GdkGravity values. move_to_rect isn't exposed by the
		// GtkSharp managed binding, so it's P/Invoked here. This lives in the
		// non-generic type because [DllImport] can't be applied inside a generic
		// class (CS7042).
		[Flags]
		public enum Gravity : int
		{
			GDK_GRAVITY_NORTH_WEST = 1
		}
		
		[Flags]
		public enum AnchorHint : int
		{
			None = 0,
			GDK_ANCHOR_SLIDE_X = 1 << 2,
			GDK_ANCHOR_SLIDE_Y = 1 << 3,
			GDK_ANCHOR_FLIP_X = 1 << 4,
			GDK_ANCHOR_FLIP_Y = 1 << 5,
			GDK_ANCHOR_RESIZE_X = 1 << 6,
			GDK_ANCHOR_RESIZE_Y = 1 << 7
		}
		
		[StructLayout(LayoutKind.Sequential)]
		public struct GdkRect { public int X, Y, Width, Height; }



		static class NMWindows
		{

#if NET

			static NMWindows()
			{
				DllImportResolverManager.Add((name, assembly, path) =>
				{
					// Use custom import resolver for libwebkit2gtk
					// Try loading 4.1 first, if that fails, return to default handling
					if (name == libwebkit) 
					{
						IntPtr result = IntPtr.Zero;
						if (!NativeLibrary.TryLoad("libwebkit2gtk-4.1.so.0", assembly, path, out result))
						{
							return IntPtr.Zero;
						}

						return result;
					}

					return IntPtr.Zero;
				});
			}
#endif

#if GTK2
			const string plat = "win32-";
#elif GTK3
			const string plat = "";
#endif
			const string ext = "-0.dll";
			const string extalt = ".dll";
			const string libgobject = "libgobject-2.0" + ext;
			const string libglib = "libglib-2.0" + ext;
			const string libgio = "libgio-2.0" + ext;
			const string libgtk = "libgtk-" + plat + ver + ext;
			const string libgdk = "libgdk-" + plat + ver + ext;
			const string libpango = "libpango-1.0" + ext;
			const string libpangocairo = "libpangocairo-1.0" + ext;
			const string libpangoft2 = "libpangoft2-1.0" + ext;
			const string libfontconfig = "libfontconfig" + extalt;
			const string libwebkit = "libwebkit2gtk-4.0.so.37";
			const string libjavascriptcore = "libjavascriptcoregtk-4.1.so.0";

			[DllImport(libgobject, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_signal_connect_data(IntPtr instance, string name, Delegate callback, IntPtr data, IntPtr destroy_data, int flags);

			[DllImport(libgobject, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_signal_stop_emission_by_name(IntPtr instance, string name);

			[DllImport(libgobject, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_object_unref(IntPtr instance);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_bytes_new(byte[] data, IntPtr size);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_bytes_unref(IntPtr bytes);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint g_quark_from_string(string str);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_error_new_literal(uint domain, int code, string message);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_error_free(IntPtr error);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_dgettext(string domain, string msgid);

			[DllImport(libgio, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_memory_input_stream_new_from_bytes(IntPtr bytes);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_new();

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_load_uri(IntPtr web_view, string uri);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_uri(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_load_html(IntPtr web_view, string content, string base_uri);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_title(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_reload(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_stop_loading(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool webkit_web_view_can_go_back(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_go_back(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool webkit_web_view_can_go_forward(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_go_forward(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_run_javascript(IntPtr web_view, string script, IntPtr cancellable, Delegate callback, IntPtr user_data);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_run_javascript_finish(IntPtr web_view, IntPtr result, IntPtr error);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_global_context(IntPtr js_result);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_value(IntPtr js_result);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr JSValueToStringCopy(IntPtr context, IntPtr value, IntPtr idk);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static int JSStringGetMaximumUTF8CStringSize(IntPtr js_str_value);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void JSStringGetUTF8CString(IntPtr js_str_value, IntPtr str_value, int str_length);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void JSStringRelease(IntPtr js_str_value);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_navigation_policy_decision_get_request(IntPtr decision);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_request_get_uri(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_user_content_manager(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_user_content_manager_add_script(IntPtr manager, IntPtr script);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool webkit_user_content_manager_register_script_message_handler(IntPtr manager, string name);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_user_script_new(string source, WebKitUserContentInjectedFrames injected_frames, WebKitUserScriptInjectionTime injection_time, string whitelist, string blacklist);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_type();

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_js_value(IntPtr js_result);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_context(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_context_register_uri_scheme(IntPtr context, string scheme, Delegate callback, IntPtr user_data, IntPtr user_data_destroy_func);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_context_get_security_manager(IntPtr context);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_security_manager_register_uri_scheme_as_secure(IntPtr security_manager, string scheme);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_security_manager_register_uri_scheme_as_cors_enabled(IntPtr security_manager, string scheme);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_request_get_web_view(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_request_get_uri(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_request_get_http_method(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_request_finish(IntPtr request, IntPtr stream, long stream_length, string content_type);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_request_finish_error(IntPtr request, IntPtr error);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_request_finish_with_response(IntPtr request, IntPtr response);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_response_new(IntPtr input_stream, long stream_length);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_response_set_status(IntPtr response, uint status_code, string reason_phrase);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_response_set_content_type(IntPtr response, string content_type);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_response_set_http_headers(IntPtr response, IntPtr headers);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr soup_message_headers_new(int type);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void soup_message_headers_append(IntPtr hdrs, string name, string value);

			[DllImport(libjavascriptcore, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr jsc_value_to_string (IntPtr value);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_clipboard_wait_for_targets(IntPtr cp, out IntPtr atoms, out int number);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_entry_set_placeholder_text(IntPtr entry, string text);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_print_settings_get_page_ranges(IntPtr handle, out int num_ranges);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_color_chooser_dialog_new(string title, IntPtr parent);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_color_chooser_get_rgba(IntPtr chooser, out RGBA color);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_color_chooser_set_rgba(IntPtr chooser, double[] color);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_color_chooser_set_use_alpha(IntPtr chooser, bool use_alpha);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_color_chooser_get_use_alpha(IntPtr chooser);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_font_chooser_dialog_new(string title, IntPtr parent);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_font_chooser_get_font(IntPtr fontchooser);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_font_chooser_set_font(IntPtr fontchooser, string fontname);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_file_new_for_path(string path);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_app_chooser_dialog_new(IntPtr parrent, int flags, IntPtr file);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_application_prefers_app_menu(IntPtr application);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_header_bar_new();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_window_set_titlebar(IntPtr window, IntPtr widget);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_header_bar_pack_start(IntPtr bar, IntPtr child);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_header_bar_pack_end(IntPtr bar, IntPtr child);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_header_bar_set_show_close_button(IntPtr bar, bool setting);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_selection_data_get_uris(IntPtr raw);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_selection_data_set_uris(IntPtr raw, IntPtr[] uris);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_print_unix_dialog_get_embed_page_setup(IntPtr raw);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_print_unix_dialog_set_embed_page_setup(IntPtr raw, bool embed);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_grid_get_child_at(IntPtr raw, int left, int top);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_button_get_event_window(IntPtr button);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint gtk_get_major_version();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint gtk_get_minor_version();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint gtk_get_micro_version();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_grab_add(IntPtr widget);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_grab_remove(IntPtr widget);

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gdk_cairo_get_clip_rectangle(IntPtr context, IntPtr rect);

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gdk_get_default_root_window();

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gdk_pixbuf_get_from_window(IntPtr window, int x, int y, int width, int height);

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gdk_window_move_to_rect(IntPtr window, ref GdkRect rect, Gravity rect_anchor, Gravity window_anchor, AnchorHint anchor_hints, int rect_anchor_dx, int rect_anchor_dy);
			[DllImport(libpango, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool pango_font_has_char(IntPtr font, int wc);
			[DllImport(libpango, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_context_load_font(IntPtr context, IntPtr description);
			[DllImport(libpango, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_font_describe(IntPtr font);
			[DllImport(libpangocairo, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_cairo_font_map_new();
			[DllImport(libpangocairo, CallingConvention = CallingConvention.Cdecl)]
			public extern static void pango_cairo_font_map_set_default(IntPtr fontMap);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_fc_font_description_from_pattern(IntPtr fcpattern, bool includeSize);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_fc_font_get_pattern(IntPtr font);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool FcInit();
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr FcConfigGetCurrent();
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool FcConfigAppFontAddFile(IntPtr fc, string fileName);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr FcConfigGetFonts(IntPtr fc, FcSetName setName);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static int FcPatternGetString(IntPtr p, string objectname, int n, out IntPtr s);
		}

		static class NMLinux
		{

#if NET

			static NMLinux()
			{
				DllImportResolverManager.Add((name, assembly, path) =>
				{
					// Use custom import resolver for libwebkit2gtk
					// Try loading 4.1 first, if that fails, return to default handling
					if (name == libwebkit) 
					{
						IntPtr result = IntPtr.Zero;
						if (!NativeLibrary.TryLoad("libwebkit2gtk-4.1.so.0", assembly, path, out result))
						{
							return IntPtr.Zero;
						}

						return result;
					}

					return IntPtr.Zero;
				});
			}
#endif

#if GTK2
			const string plat = "x11-";
#elif GTK3
			const string plat = "";
#endif
			const string ext = ".so.0";
			const string extalt = ".so.1";
			const string libgobject = "libgobject-2.0" + ext;
			const string libglib = "libglib-2.0" + ext;
			const string libgio = "libgio-2.0" + ext;
			const string libgtk = "libgtk-" + plat + ver + ext;
			const string libgdk = "libgdk-" + plat + ver + ext;
			const string libpango = "libpango-1.0" + ext;
			const string libpangocairo = "libpangocairo-1.0" + ext;
			const string libpangoft2 = "libpangoft2-1.0" + ext;
			const string libfontconfig = "libfontconfig" + extalt;
			const string libwebkit = "libwebkit2gtk-4.0.so.37";
			const string libjavascriptcore = "libjavascriptcoregtk-4.1.so.0";

			[DllImport(libgobject, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_signal_connect_data(IntPtr instance, string name, Delegate callback, IntPtr data, IntPtr destroy_data, int flags);

			[DllImport(libgobject, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_signal_stop_emission_by_name(IntPtr instance, string name);

			[DllImport(libgobject, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_object_unref(IntPtr instance);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_bytes_new(byte[] data, IntPtr size);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_bytes_unref(IntPtr bytes);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint g_quark_from_string(string str);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_error_new_literal(uint domain, int code, string message);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_error_free(IntPtr error);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_dgettext(string domain, string msgid);

			[DllImport(libgio, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_memory_input_stream_new_from_bytes(IntPtr bytes);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_new();

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_load_uri(IntPtr web_view, string uri);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_uri(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_load_html(IntPtr web_view, string content, string base_uri);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_title(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_reload(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_stop_loading(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool webkit_web_view_can_go_back(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_go_back(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool webkit_web_view_can_go_forward(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_go_forward(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_run_javascript(IntPtr web_view, string script, IntPtr cancellable, Delegate callback, IntPtr user_data);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_run_javascript_finish(IntPtr web_view, IntPtr result, IntPtr error);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_global_context(IntPtr js_result);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_value(IntPtr js_result);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr JSValueToStringCopy(IntPtr context, IntPtr value, IntPtr idk);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static int JSStringGetMaximumUTF8CStringSize(IntPtr js_str_value);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void JSStringGetUTF8CString(IntPtr js_str_value, IntPtr str_value, int str_length);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void JSStringRelease(IntPtr js_str_value);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_navigation_policy_decision_get_request(IntPtr decision);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_request_get_uri(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_user_content_manager(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_user_content_manager_add_script(IntPtr manager, IntPtr script);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool webkit_user_content_manager_register_script_message_handler(IntPtr manager, string name);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_user_script_new(string source, WebKitUserContentInjectedFrames injected_frames, WebKitUserScriptInjectionTime injection_time, string whitelist, string blacklist);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_type();

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_js_value(IntPtr js_result);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_context(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_context_register_uri_scheme(IntPtr context, string scheme, Delegate callback, IntPtr user_data, IntPtr user_data_destroy_func);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_context_get_security_manager(IntPtr context);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_security_manager_register_uri_scheme_as_secure(IntPtr security_manager, string scheme);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_security_manager_register_uri_scheme_as_cors_enabled(IntPtr security_manager, string scheme);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_request_get_web_view(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_request_get_uri(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_request_get_http_method(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_request_finish(IntPtr request, IntPtr stream, long stream_length, string content_type);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_request_finish_error(IntPtr request, IntPtr error);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_request_finish_with_response(IntPtr request, IntPtr response);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_response_new(IntPtr input_stream, long stream_length);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_response_set_status(IntPtr response, uint status_code, string reason_phrase);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_response_set_content_type(IntPtr response, string content_type);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_response_set_http_headers(IntPtr response, IntPtr headers);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr soup_message_headers_new(int type);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void soup_message_headers_append(IntPtr hdrs, string name, string value);

			[DllImport(libjavascriptcore, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr jsc_value_to_string (IntPtr value);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_clipboard_wait_for_targets(IntPtr cp, out IntPtr atoms, out int number);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_entry_set_placeholder_text(IntPtr entry, string text);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_print_settings_get_page_ranges(IntPtr handle, out int num_ranges);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_color_chooser_dialog_new(string title, IntPtr parent);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_color_chooser_get_rgba(IntPtr chooser, out RGBA color);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_color_chooser_set_rgba(IntPtr chooser, double[] color);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_color_chooser_set_use_alpha(IntPtr chooser, bool use_alpha);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_color_chooser_get_use_alpha(IntPtr chooser);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_font_chooser_dialog_new(string title, IntPtr parent);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_font_chooser_get_font(IntPtr fontchooser);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_font_chooser_set_font(IntPtr fontchooser, string fontname);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_file_new_for_path(string path);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_app_chooser_dialog_new(IntPtr parrent, int flags, IntPtr file);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_application_prefers_app_menu(IntPtr application);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_header_bar_new();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_window_set_titlebar(IntPtr window, IntPtr widget);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_header_bar_pack_start(IntPtr bar, IntPtr child);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_header_bar_pack_end(IntPtr bar, IntPtr child);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_header_bar_set_show_close_button(IntPtr bar, bool setting);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_selection_data_get_uris(IntPtr raw);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_selection_data_set_uris(IntPtr raw, IntPtr[] uris);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_print_unix_dialog_get_embed_page_setup(IntPtr raw);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_print_unix_dialog_set_embed_page_setup(IntPtr raw, bool embed);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_grid_get_child_at(IntPtr raw, int left, int top);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_button_get_event_window(IntPtr button);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint gtk_get_major_version();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint gtk_get_minor_version();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint gtk_get_micro_version();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_grab_add(IntPtr widget);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_grab_remove(IntPtr widget);

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gdk_cairo_get_clip_rectangle(IntPtr context, IntPtr rect);

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gdk_get_default_root_window();

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gdk_pixbuf_get_from_window(IntPtr window, int x, int y, int width, int height);

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gdk_window_move_to_rect(IntPtr window, ref GdkRect rect, Gravity rect_anchor, Gravity window_anchor, AnchorHint anchor_hints, int rect_anchor_dx, int rect_anchor_dy);
			[DllImport(libpango, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool pango_font_has_char(IntPtr font, int wc);
			[DllImport(libpango, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_context_load_font(IntPtr context, IntPtr description);
			[DllImport(libpango, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_font_describe(IntPtr font);
			[DllImport(libpangocairo, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_cairo_font_map_new();
			[DllImport(libpangocairo, CallingConvention = CallingConvention.Cdecl)]
			public extern static void pango_cairo_font_map_set_default(IntPtr fontMap);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_fc_font_description_from_pattern(IntPtr fcpattern, bool includeSize);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_fc_font_get_pattern(IntPtr font);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool FcInit();
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr FcConfigGetCurrent();
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool FcConfigAppFontAddFile(IntPtr fc, string fileName);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr FcConfigGetFonts(IntPtr fc, FcSetName setName);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static int FcPatternGetString(IntPtr p, string objectname, int n, out IntPtr s);
		}

		static class NMMac
		{

#if NET

			static NMMac()
			{
				DllImportResolverManager.Add((name, assembly, path) =>
				{
					// Use custom import resolver for libwebkit2gtk
					// Try loading 4.1 first, if that fails, return to default handling
					if (name == libwebkit) 
					{
						IntPtr result = IntPtr.Zero;
						if (!NativeLibrary.TryLoad("libwebkit2gtk-4.1.so.0", assembly, path, out result))
						{
							return IntPtr.Zero;
						}

						return result;
					}

					return IntPtr.Zero;
				});
			}
#endif

#if GTK2
			const string plat = "quartz-";
#elif GTK3
			const string plat = "";
#endif
			const string ext = ".dylib";
			const string extalt = ".dylib";
			const string libgobject = "libgobject-2.0" + ext;
			const string libglib = "libglib-2.0" + ext;
			const string libgio = "libgio-2.0" + ext;
			const string libgtk = "libgtk-" + plat + ver + ext;
			const string libgdk = "libgdk-" + plat + ver + ext;
			const string libpango = "libpango-1.0" + ext;
			const string libpangocairo = "libpangocairo-1.0" + ext;
			const string libpangoft2 = "libpangoft2-1.0" + ext;
			const string libfontconfig = "libfontconfig" + extalt;
			const string libwebkit = "libwebkit2gtk-4.0.so.37";
			const string libjavascriptcore = "libjavascriptcoregtk-4.1.so.0";

			[DllImport(libgobject, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_signal_connect_data(IntPtr instance, string name, Delegate callback, IntPtr data, IntPtr destroy_data, int flags);

			[DllImport(libgobject, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_signal_stop_emission_by_name(IntPtr instance, string name);

			[DllImport(libgobject, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_object_unref(IntPtr instance);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_bytes_new(byte[] data, IntPtr size);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_bytes_unref(IntPtr bytes);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint g_quark_from_string(string str);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_error_new_literal(uint domain, int code, string message);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static void g_error_free(IntPtr error);

			[DllImport(libglib, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_dgettext(string domain, string msgid);

			[DllImport(libgio, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_memory_input_stream_new_from_bytes(IntPtr bytes);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_new();

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_load_uri(IntPtr web_view, string uri);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_uri(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_load_html(IntPtr web_view, string content, string base_uri);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_title(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_reload(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_stop_loading(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool webkit_web_view_can_go_back(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_go_back(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool webkit_web_view_can_go_forward(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_go_forward(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_view_run_javascript(IntPtr web_view, string script, IntPtr cancellable, Delegate callback, IntPtr user_data);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_run_javascript_finish(IntPtr web_view, IntPtr result, IntPtr error);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_global_context(IntPtr js_result);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_value(IntPtr js_result);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr JSValueToStringCopy(IntPtr context, IntPtr value, IntPtr idk);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static int JSStringGetMaximumUTF8CStringSize(IntPtr js_str_value);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void JSStringGetUTF8CString(IntPtr js_str_value, IntPtr str_value, int str_length);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void JSStringRelease(IntPtr js_str_value);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_navigation_policy_decision_get_request(IntPtr decision);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_request_get_uri(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_user_content_manager(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_user_content_manager_add_script(IntPtr manager, IntPtr script);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool webkit_user_content_manager_register_script_message_handler(IntPtr manager, string name);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_user_script_new(string source, WebKitUserContentInjectedFrames injected_frames, WebKitUserScriptInjectionTime injection_time, string whitelist, string blacklist);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_type();

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_javascript_result_get_js_value(IntPtr js_result);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_view_get_context(IntPtr web_view);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_web_context_register_uri_scheme(IntPtr context, string scheme, Delegate callback, IntPtr user_data, IntPtr user_data_destroy_func);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_web_context_get_security_manager(IntPtr context);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_security_manager_register_uri_scheme_as_secure(IntPtr security_manager, string scheme);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_security_manager_register_uri_scheme_as_cors_enabled(IntPtr security_manager, string scheme);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_request_get_web_view(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_request_get_uri(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_request_get_http_method(IntPtr request);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_request_finish(IntPtr request, IntPtr stream, long stream_length, string content_type);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_request_finish_error(IntPtr request, IntPtr error);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_request_finish_with_response(IntPtr request, IntPtr response);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr webkit_uri_scheme_response_new(IntPtr input_stream, long stream_length);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_response_set_status(IntPtr response, uint status_code, string reason_phrase);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_response_set_content_type(IntPtr response, string content_type);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void webkit_uri_scheme_response_set_http_headers(IntPtr response, IntPtr headers);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr soup_message_headers_new(int type);

			[DllImport(libwebkit, CallingConvention = CallingConvention.Cdecl)]
			public extern static void soup_message_headers_append(IntPtr hdrs, string name, string value);

			[DllImport(libjavascriptcore, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr jsc_value_to_string (IntPtr value);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_clipboard_wait_for_targets(IntPtr cp, out IntPtr atoms, out int number);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_entry_set_placeholder_text(IntPtr entry, string text);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_print_settings_get_page_ranges(IntPtr handle, out int num_ranges);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_color_chooser_dialog_new(string title, IntPtr parent);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_color_chooser_get_rgba(IntPtr chooser, out RGBA color);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_color_chooser_set_rgba(IntPtr chooser, double[] color);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_color_chooser_set_use_alpha(IntPtr chooser, bool use_alpha);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_color_chooser_get_use_alpha(IntPtr chooser);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_font_chooser_dialog_new(string title, IntPtr parent);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_font_chooser_get_font(IntPtr fontchooser);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_font_chooser_set_font(IntPtr fontchooser, string fontname);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr g_file_new_for_path(string path);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_app_chooser_dialog_new(IntPtr parrent, int flags, IntPtr file);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_application_prefers_app_menu(IntPtr application);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_header_bar_new();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_window_set_titlebar(IntPtr window, IntPtr widget);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_header_bar_pack_start(IntPtr bar, IntPtr child);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_header_bar_pack_end(IntPtr bar, IntPtr child);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_header_bar_set_show_close_button(IntPtr bar, bool setting);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_selection_data_get_uris(IntPtr raw);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_selection_data_set_uris(IntPtr raw, IntPtr[] uris);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gtk_print_unix_dialog_get_embed_page_setup(IntPtr raw);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_print_unix_dialog_set_embed_page_setup(IntPtr raw, bool embed);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_grid_get_child_at(IntPtr raw, int left, int top);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gtk_button_get_event_window(IntPtr button);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint gtk_get_major_version();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint gtk_get_minor_version();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static uint gtk_get_micro_version();

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_grab_add(IntPtr widget);

			[DllImport(libgtk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gtk_grab_remove(IntPtr widget);

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool gdk_cairo_get_clip_rectangle(IntPtr context, IntPtr rect);

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gdk_get_default_root_window();

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr gdk_pixbuf_get_from_window(IntPtr window, int x, int y, int width, int height);

			[DllImport(libgdk, CallingConvention = CallingConvention.Cdecl)]
			public extern static void gdk_window_move_to_rect(IntPtr window, ref GdkRect rect, Gravity rect_anchor, Gravity window_anchor, AnchorHint anchor_hints, int rect_anchor_dx, int rect_anchor_dy);
			[DllImport(libpango, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool pango_font_has_char(IntPtr font, int wc);
			[DllImport(libpango, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_context_load_font(IntPtr context, IntPtr description);
			[DllImport(libpango, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_font_describe(IntPtr font);
			[DllImport(libpangocairo, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_cairo_font_map_new();
			[DllImport(libpangocairo, CallingConvention = CallingConvention.Cdecl)]
			public extern static void pango_cairo_font_map_set_default(IntPtr fontMap);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_fc_font_description_from_pattern(IntPtr fcpattern, bool includeSize);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr pango_fc_font_get_pattern(IntPtr font);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool FcInit();
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr FcConfigGetCurrent();
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static bool FcConfigAppFontAddFile(IntPtr fc, string fileName);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static IntPtr FcConfigGetFonts(IntPtr fc, FcSetName setName);
			[DllImport(libpangoft2, CallingConvention = CallingConvention.Cdecl)]
			public extern static int FcPatternGetString(IntPtr p, string objectname, int n, out IntPtr s);
		}

		public static string GetString(IntPtr handle)
		{
			if (handle == IntPtr.Zero)
				return "";

			int len = 0;
			while (Marshal.ReadByte(handle, len) != 0)
				len++;

			var bytes = new byte[len];
			Marshal.Copy(handle, bytes, 0, bytes.Length);
			return Encoding.UTF8.GetString(bytes);
		}

		public static void g_signal_connect_data(IntPtr instance, string name, Delegate callback, IntPtr data, IntPtr destroy_data, int flags)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.g_signal_connect_data(instance, name, callback, data, destroy_data, flags);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.g_signal_connect_data(instance, name, callback, data, destroy_data, flags);
			else
				NMWindows.g_signal_connect_data(instance, name, callback, data, destroy_data, flags);
		}

		public static void g_signal_stop_emission_by_name(IntPtr instance, string name)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.g_signal_stop_emission_by_name(instance, name);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.g_signal_stop_emission_by_name(instance, name);
			else
				NMWindows.g_signal_stop_emission_by_name(instance, name);
		}

		public static void g_object_unref(IntPtr instance)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.g_object_unref(instance);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.g_object_unref(instance);
			else
				NMWindows.g_object_unref(instance);
		}

		public static IntPtr g_bytes_new(byte[] data, IntPtr size)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.g_bytes_new(data, size);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.g_bytes_new(data, size);
			else
				return NMWindows.g_bytes_new(data, size);
		}

		public static void g_bytes_unref(IntPtr bytes)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.g_bytes_unref(bytes);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.g_bytes_unref(bytes);
			else
				NMWindows.g_bytes_unref(bytes);
		}

		public static uint g_quark_from_string(string str)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.g_quark_from_string(str);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.g_quark_from_string(str);
			else
				return NMWindows.g_quark_from_string(str);
		}

		public static IntPtr g_error_new_literal(uint domain, int code, string message)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.g_error_new_literal(domain, code, message);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.g_error_new_literal(domain, code, message);
			else
				return NMWindows.g_error_new_literal(domain, code, message);
		}

		public static void g_error_free(IntPtr error)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.g_error_free(error);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.g_error_free(error);
			else
				NMWindows.g_error_free(error);
		}

		public static IntPtr g_dgettext(string domain, string msgid)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.g_dgettext(domain, msgid);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.g_dgettext(domain, msgid);
			else
				return NMWindows.g_dgettext(domain, msgid);
		}

		public static IntPtr g_memory_input_stream_new_from_bytes(IntPtr bytes)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.g_memory_input_stream_new_from_bytes(bytes);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.g_memory_input_stream_new_from_bytes(bytes);
			else
				return NMWindows.g_memory_input_stream_new_from_bytes(bytes);
		}

		public static bool gtk_clipboard_wait_for_targets(IntPtr cp, out IntPtr atoms, out int number)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_clipboard_wait_for_targets(cp, out atoms, out number);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_clipboard_wait_for_targets(cp, out atoms, out number);
			else
				return NMWindows.gtk_clipboard_wait_for_targets(cp, out atoms, out number);
		}

		public static void gtk_entry_set_placeholder_text(IntPtr entry, string text)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_entry_set_placeholder_text(entry, text);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_entry_set_placeholder_text(entry, text);
			else
				NMWindows.gtk_entry_set_placeholder_text(entry, text);
		}

		public static IntPtr gtk_print_settings_get_page_ranges(IntPtr handle, out int num_ranges)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_print_settings_get_page_ranges(handle, out num_ranges);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_print_settings_get_page_ranges(handle, out num_ranges);
			else
				return NMWindows.gtk_print_settings_get_page_ranges(handle, out num_ranges);
		}

		public static IntPtr gtk_color_chooser_dialog_new(string title, IntPtr parent)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_color_chooser_dialog_new(title, parent);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_color_chooser_dialog_new(title, parent);
			else
				return NMWindows.gtk_color_chooser_dialog_new(title, parent);
		}

		public static void gtk_color_chooser_get_rgba(IntPtr chooser, out RGBA color)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_color_chooser_get_rgba(chooser, out color);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_color_chooser_get_rgba(chooser, out color);
			else
				NMWindows.gtk_color_chooser_get_rgba(chooser, out color);
		}

		public static void gtk_color_chooser_set_rgba(IntPtr chooser, double[] color)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_color_chooser_set_rgba(chooser, color);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_color_chooser_set_rgba(chooser, color);
			else
				NMWindows.gtk_color_chooser_set_rgba(chooser, color);
		}

		public static void gtk_color_chooser_set_use_alpha(IntPtr chooser, bool use_alpha)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_color_chooser_set_use_alpha(chooser, use_alpha);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_color_chooser_set_use_alpha(chooser, use_alpha);
			else
				NMWindows.gtk_color_chooser_set_use_alpha(chooser, use_alpha);
		}

		public static bool gtk_color_chooser_get_use_alpha(IntPtr chooser)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_color_chooser_get_use_alpha(chooser);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_color_chooser_get_use_alpha(chooser);
			else
				return NMWindows.gtk_color_chooser_get_use_alpha(chooser);
		}

		public static IntPtr gtk_font_chooser_dialog_new(string title, IntPtr parent)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_font_chooser_dialog_new(title, parent);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_font_chooser_dialog_new(title, parent);
			else
				return NMWindows.gtk_font_chooser_dialog_new(title, parent);
		}

		public static string gtk_font_chooser_get_font(IntPtr fontchooser)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return GetString(NMLinux.gtk_font_chooser_get_font(fontchooser));
			else if (EtoEnvironment.Platform.IsMac)
				return GetString(NMMac.gtk_font_chooser_get_font(fontchooser));
			else
				return GetString(NMWindows.gtk_font_chooser_get_font(fontchooser));
		}

		public static void gtk_font_chooser_set_font(IntPtr fontchooser, string fontname)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_font_chooser_set_font(fontchooser, fontname);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_font_chooser_set_font(fontchooser, fontname);
			else
				NMWindows.gtk_font_chooser_set_font(fontchooser, fontname);
		}

		public static IntPtr g_file_new_for_path(string path)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.g_file_new_for_path(path);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.g_file_new_for_path(path);
			else
				return NMWindows.g_file_new_for_path(path);
		}

		public static IntPtr gtk_app_chooser_dialog_new(IntPtr parrent, int flags, IntPtr file)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_app_chooser_dialog_new(parrent, flags, file);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_app_chooser_dialog_new(parrent, flags, file);
			else
				return NMWindows.gtk_app_chooser_dialog_new(parrent, flags, file);
		}

		public static bool gtk_application_prefers_app_menu(IntPtr application)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_application_prefers_app_menu(application);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_application_prefers_app_menu(application);
			else
				return NMWindows.gtk_application_prefers_app_menu(application);
		}

		public static IntPtr gtk_header_bar_new()
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_header_bar_new();
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_header_bar_new();
			else
				return NMWindows.gtk_header_bar_new();
		}

		public static void gtk_window_set_titlebar(IntPtr window, IntPtr widget)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_window_set_titlebar(window, widget);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_window_set_titlebar(window, widget);
			else
				NMWindows.gtk_window_set_titlebar(window, widget);
		}

		public static void gtk_header_bar_pack_start(IntPtr bar, IntPtr child)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_header_bar_pack_start(bar, child);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_header_bar_pack_start(bar, child);
			else
				NMWindows.gtk_header_bar_pack_start(bar, child);
		}

		public static void gtk_header_bar_pack_end(IntPtr bar, IntPtr child)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_header_bar_pack_end(bar, child);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_header_bar_pack_end(bar, child);
			else
				NMWindows.gtk_header_bar_pack_end(bar, child);
		}

		public static void gtk_header_bar_set_show_close_button(IntPtr bar, bool setting)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_header_bar_set_show_close_button(bar, setting);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_header_bar_set_show_close_button(bar, setting);
			else
				NMWindows.gtk_header_bar_set_show_close_button(bar, setting);
		}

		public static IntPtr gtk_selection_data_get_uris(IntPtr raw)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_selection_data_get_uris(raw);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_selection_data_get_uris(raw);
			else
				return NMWindows.gtk_selection_data_get_uris(raw);
		}

		public static bool gtk_selection_data_set_uris(IntPtr raw, IntPtr[] uris)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_selection_data_set_uris(raw, uris);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_selection_data_set_uris(raw, uris);
			else
				return NMWindows.gtk_selection_data_set_uris(raw, uris);
		}

		public static bool gtk_print_unix_dialog_get_embed_page_setup(IntPtr raw)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_print_unix_dialog_get_embed_page_setup(raw);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_print_unix_dialog_get_embed_page_setup(raw);
			else
				return NMWindows.gtk_print_unix_dialog_get_embed_page_setup(raw);
		}

		public static void gtk_print_unix_dialog_set_embed_page_setup(IntPtr raw, bool embed)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_print_unix_dialog_set_embed_page_setup(raw, embed);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_print_unix_dialog_set_embed_page_setup(raw, embed);
			else
				NMWindows.gtk_print_unix_dialog_set_embed_page_setup(raw, embed);
		}

		public static IntPtr gtk_grid_get_child_at(IntPtr raw, int left, int top)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_grid_get_child_at(raw, left, top);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_grid_get_child_at(raw, left, top);
			else
				return NMWindows.gtk_grid_get_child_at(raw, left, top);
		}

		public static IntPtr gtk_button_get_event_window(IntPtr button)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_button_get_event_window(button);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_button_get_event_window(button);
			else
				return NMWindows.gtk_button_get_event_window(button);
		}

		public static uint gtk_get_major_version()
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_get_major_version();
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_get_major_version();
			else
				return NMWindows.gtk_get_major_version();
		}

		public static uint gtk_get_minor_version()
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_get_minor_version();
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_get_minor_version();
			else
				return NMWindows.gtk_get_minor_version();
		}

		public static uint gtk_get_micro_version()
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gtk_get_micro_version();
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gtk_get_micro_version();
			else
				return NMWindows.gtk_get_micro_version();
		}

		public static void gtk_grab_add(IntPtr widget)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_grab_add(widget);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_grab_add(widget);
			else
				NMWindows.gtk_grab_add(widget);
		}

		public static void gtk_grab_remove(IntPtr widget)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gtk_grab_remove(widget);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gtk_grab_remove(widget);
			else
				NMWindows.gtk_grab_remove(widget);
		}

		public static IntPtr webkit_web_view_new()
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_web_view_new();
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_web_view_new();
			else
				return NMWindows.webkit_web_view_new();
		}

		public static void webkit_web_view_load_uri(IntPtr web_view, string uri)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_web_view_load_uri(web_view, uri);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_web_view_load_uri(web_view, uri);
			else
				NMWindows.webkit_web_view_load_uri(web_view, uri);
		}

		public static string webkit_web_view_get_uri(IntPtr web_view)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return GetString(NMLinux.webkit_web_view_get_uri(web_view));
			else if (EtoEnvironment.Platform.IsMac)
				return GetString(NMMac.webkit_web_view_get_uri(web_view));
			else
				return GetString(NMWindows.webkit_web_view_get_uri(web_view));
		}

		public static void webkit_web_view_load_html(IntPtr web_view, string content, string base_uri)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_web_view_load_html(web_view, content, base_uri);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_web_view_load_html(web_view, content, base_uri);
			else
				NMWindows.webkit_web_view_load_html(web_view, content, base_uri);
		}

		public static string webkit_web_view_get_title(IntPtr web_view)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return GetString(NMLinux.webkit_web_view_get_title(web_view));
			else if (EtoEnvironment.Platform.IsMac)
				return GetString(NMMac.webkit_web_view_get_title(web_view));
			else
				return GetString(NMWindows.webkit_web_view_get_title(web_view));
		}

		public static void webkit_web_view_reload(IntPtr web_view)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_web_view_reload(web_view);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_web_view_reload(web_view);
			else
				NMWindows.webkit_web_view_reload(web_view);
		}

		public static void webkit_web_view_stop_loading(IntPtr web_view)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_web_view_stop_loading(web_view);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_web_view_stop_loading(web_view);
			else
				NMWindows.webkit_web_view_stop_loading(web_view);
		}

		public static bool webkit_web_view_can_go_back(IntPtr web_view)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_web_view_can_go_back(web_view);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_web_view_can_go_back(web_view);
			else
				return NMWindows.webkit_web_view_can_go_back(web_view);
		}

		public static void webkit_web_view_go_back(IntPtr web_view)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_web_view_go_back(web_view);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_web_view_go_back(web_view);
			else
				NMWindows.webkit_web_view_go_back(web_view);
		}

		public static bool webkit_web_view_can_go_forward(IntPtr web_view)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_web_view_can_go_forward(web_view);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_web_view_can_go_forward(web_view);
			else
				return NMWindows.webkit_web_view_can_go_forward(web_view);
		}

		public static void webkit_web_view_go_forward(IntPtr web_view)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_web_view_go_forward(web_view);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_web_view_go_forward(web_view);
			else
				NMWindows.webkit_web_view_go_forward(web_view);
		}

		public static void webkit_web_view_run_javascript(IntPtr web_view, string script, IntPtr cancellable, Delegate callback, IntPtr user_data)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_web_view_run_javascript(web_view, script, cancellable, callback, user_data);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_web_view_run_javascript(web_view, script, cancellable, callback, user_data);
			else
				NMWindows.webkit_web_view_run_javascript(web_view, script, cancellable, callback, user_data);
		}

		public static IntPtr webkit_web_view_run_javascript_finish(IntPtr web_view, IntPtr result, IntPtr error)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_web_view_run_javascript_finish(web_view, result, error);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_web_view_run_javascript_finish(web_view, result, error);
			else
				return NMWindows.webkit_web_view_run_javascript_finish(web_view, result, error);
		}

		public static IntPtr webkit_javascript_result_get_global_context(IntPtr js_result)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_javascript_result_get_global_context(js_result);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_javascript_result_get_global_context(js_result);
			else
				return NMWindows.webkit_javascript_result_get_global_context(js_result);
		}

		public static IntPtr webkit_javascript_result_get_value(IntPtr js_result)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_javascript_result_get_value(js_result);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_javascript_result_get_value(js_result);
			else
				return NMWindows.webkit_javascript_result_get_value(js_result);
		}

		public static IntPtr JSValueToStringCopy(IntPtr context, IntPtr value, IntPtr idk)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.JSValueToStringCopy(context, value, idk);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.JSValueToStringCopy(context, value, idk);
			else
				return NMWindows.JSValueToStringCopy(context, value, idk);
		}

		public static int JSStringGetMaximumUTF8CStringSize(IntPtr js_str_value)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.JSStringGetMaximumUTF8CStringSize(js_str_value);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.JSStringGetMaximumUTF8CStringSize(js_str_value);
			else
				return NMWindows.JSStringGetMaximumUTF8CStringSize(js_str_value);
		}

		public static void JSStringGetUTF8CString(IntPtr js_str_value, IntPtr str_value, int str_length)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.JSStringGetUTF8CString(js_str_value, str_value, str_length);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.JSStringGetUTF8CString(js_str_value, str_value, str_length);
			else
				NMWindows.JSStringGetUTF8CString(js_str_value, str_value, str_length);
		}

		public static void JSStringRelease(IntPtr js_str_value)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.JSStringRelease(js_str_value);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.JSStringRelease(js_str_value);
			else
				NMWindows.JSStringRelease(js_str_value);
		}

		public static IntPtr webkit_navigation_policy_decision_get_request(IntPtr decision)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_navigation_policy_decision_get_request(decision);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_navigation_policy_decision_get_request(decision);
			else
				return NMWindows.webkit_navigation_policy_decision_get_request(decision);
		}

		public static string webkit_uri_request_get_uri(IntPtr request)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return GetString(NMLinux.webkit_uri_request_get_uri(request));
			else if (EtoEnvironment.Platform.IsMac)
				return GetString(NMMac.webkit_uri_request_get_uri(request));
			else
				return GetString(NMWindows.webkit_uri_request_get_uri(request));
		}

		public static IntPtr webkit_web_view_get_user_content_manager(IntPtr web_view)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_web_view_get_user_content_manager(web_view);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_web_view_get_user_content_manager(web_view);
			else
				return NMWindows.webkit_web_view_get_user_content_manager(web_view);
		}

		public static void webkit_user_content_manager_add_script(IntPtr manager, IntPtr script)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_user_content_manager_add_script(manager, script);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_user_content_manager_add_script(manager, script);
			else
				NMWindows.webkit_user_content_manager_add_script(manager, script);
		}

		public static bool webkit_user_content_manager_register_script_message_handler(IntPtr manager, string name)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_user_content_manager_register_script_message_handler(manager, name);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_user_content_manager_register_script_message_handler(manager, name);
			else
				return NMWindows.webkit_user_content_manager_register_script_message_handler(manager, name);
		}

		public static IntPtr webkit_user_script_new(string source, WebKitUserContentInjectedFrames injected_frames, WebKitUserScriptInjectionTime injection_time, string whitelist, string blacklist)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_user_script_new(source, injected_frames, injection_time, whitelist, blacklist);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_user_script_new(source, injected_frames, injection_time, whitelist, blacklist);
			else
				return NMWindows.webkit_user_script_new(source, injected_frames, injection_time, whitelist, blacklist);
		}

		public static IntPtr webkit_javascript_result_get_type()
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_javascript_result_get_type();
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_javascript_result_get_type();
			else
				return NMWindows.webkit_javascript_result_get_type();
		}

		public static IntPtr webkit_javascript_result_get_js_value(IntPtr js_result)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_javascript_result_get_js_value(js_result);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_javascript_result_get_js_value(js_result);
			else
				return NMWindows.webkit_javascript_result_get_js_value(js_result);
		}

		public static IntPtr webkit_web_view_get_context(IntPtr web_view)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_web_view_get_context(web_view);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_web_view_get_context(web_view);
			else
				return NMWindows.webkit_web_view_get_context(web_view);
		}

		public static void webkit_web_context_register_uri_scheme(IntPtr context, string scheme, Delegate callback, IntPtr user_data, IntPtr user_data_destroy_func)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_web_context_register_uri_scheme(context, scheme, callback, user_data, user_data_destroy_func);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_web_context_register_uri_scheme(context, scheme, callback, user_data, user_data_destroy_func);
			else
				NMWindows.webkit_web_context_register_uri_scheme(context, scheme, callback, user_data, user_data_destroy_func);
		}

		public static IntPtr webkit_web_context_get_security_manager(IntPtr context)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_web_context_get_security_manager(context);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_web_context_get_security_manager(context);
			else
				return NMWindows.webkit_web_context_get_security_manager(context);
		}

		public static void webkit_security_manager_register_uri_scheme_as_secure(IntPtr security_manager, string scheme)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_security_manager_register_uri_scheme_as_secure(security_manager, scheme);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_security_manager_register_uri_scheme_as_secure(security_manager, scheme);
			else
				NMWindows.webkit_security_manager_register_uri_scheme_as_secure(security_manager, scheme);
		}

		public static void webkit_security_manager_register_uri_scheme_as_cors_enabled(IntPtr security_manager, string scheme)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_security_manager_register_uri_scheme_as_cors_enabled(security_manager, scheme);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_security_manager_register_uri_scheme_as_cors_enabled(security_manager, scheme);
			else
				NMWindows.webkit_security_manager_register_uri_scheme_as_cors_enabled(security_manager, scheme);
		}

		public static IntPtr webkit_uri_scheme_request_get_web_view(IntPtr request)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_uri_scheme_request_get_web_view(request);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_uri_scheme_request_get_web_view(request);
			else
				return NMWindows.webkit_uri_scheme_request_get_web_view(request);
		}

		public static string webkit_uri_scheme_request_get_uri(IntPtr request)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return GetString(NMLinux.webkit_uri_scheme_request_get_uri(request));
			else if (EtoEnvironment.Platform.IsMac)
				return GetString(NMMac.webkit_uri_scheme_request_get_uri(request));
			else
				return GetString(NMWindows.webkit_uri_scheme_request_get_uri(request));
		}

		public static string webkit_uri_scheme_request_get_http_method(IntPtr request)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return GetString(NMLinux.webkit_uri_scheme_request_get_http_method(request));
			else if (EtoEnvironment.Platform.IsMac)
				return GetString(NMMac.webkit_uri_scheme_request_get_http_method(request));
			else
				return GetString(NMWindows.webkit_uri_scheme_request_get_http_method(request));
		}

		public static void webkit_uri_scheme_request_finish(IntPtr request, IntPtr stream, long stream_length, string content_type)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_uri_scheme_request_finish(request, stream, stream_length, content_type);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_uri_scheme_request_finish(request, stream, stream_length, content_type);
			else
				NMWindows.webkit_uri_scheme_request_finish(request, stream, stream_length, content_type);
		}

		public static void webkit_uri_scheme_request_finish_error(IntPtr request, IntPtr error)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_uri_scheme_request_finish_error(request, error);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_uri_scheme_request_finish_error(request, error);
			else
				NMWindows.webkit_uri_scheme_request_finish_error(request, error);
		}

		public static void webkit_uri_scheme_request_finish_with_response(IntPtr request, IntPtr response)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_uri_scheme_request_finish_with_response(request, response);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_uri_scheme_request_finish_with_response(request, response);
			else
				NMWindows.webkit_uri_scheme_request_finish_with_response(request, response);
		}

		public static IntPtr webkit_uri_scheme_response_new(IntPtr input_stream, long stream_length)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.webkit_uri_scheme_response_new(input_stream, stream_length);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.webkit_uri_scheme_response_new(input_stream, stream_length);
			else
				return NMWindows.webkit_uri_scheme_response_new(input_stream, stream_length);
		}

		public static void webkit_uri_scheme_response_set_status(IntPtr response, uint status_code, string reason_phrase)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_uri_scheme_response_set_status(response, status_code, reason_phrase);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_uri_scheme_response_set_status(response, status_code, reason_phrase);
			else
				NMWindows.webkit_uri_scheme_response_set_status(response, status_code, reason_phrase);
		}

		public static void webkit_uri_scheme_response_set_content_type(IntPtr response, string content_type)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_uri_scheme_response_set_content_type(response, content_type);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_uri_scheme_response_set_content_type(response, content_type);
			else
				NMWindows.webkit_uri_scheme_response_set_content_type(response, content_type);
		}

		public static void webkit_uri_scheme_response_set_http_headers(IntPtr response, IntPtr headers)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.webkit_uri_scheme_response_set_http_headers(response, headers);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.webkit_uri_scheme_response_set_http_headers(response, headers);
			else
				NMWindows.webkit_uri_scheme_response_set_http_headers(response, headers);
		}

		public static IntPtr soup_message_headers_new(int type)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.soup_message_headers_new(type);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.soup_message_headers_new(type);
			else
				return NMWindows.soup_message_headers_new(type);
		}

		public static void soup_message_headers_append(IntPtr hdrs, string name, string value)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.soup_message_headers_append(hdrs, name, value);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.soup_message_headers_append(hdrs, name, value);
			else
				NMWindows.soup_message_headers_append(hdrs, name, value);
		}

		public static string jsc_value_to_string (IntPtr value)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return GetString(NMLinux.jsc_value_to_string(value));
			else if (EtoEnvironment.Platform.IsMac)
				return GetString(NMMac.jsc_value_to_string(value));
			else
				return GetString(NMWindows.jsc_value_to_string(value));
		}

		public static bool gdk_cairo_get_clip_rectangle(IntPtr context, IntPtr rect)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gdk_cairo_get_clip_rectangle(context, rect);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gdk_cairo_get_clip_rectangle(context, rect);
			else
				return NMWindows.gdk_cairo_get_clip_rectangle(context, rect);
		}

		public static IntPtr gdk_get_default_root_window()
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gdk_get_default_root_window();
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gdk_get_default_root_window();
			else
				return NMWindows.gdk_get_default_root_window();
		}

		public static IntPtr gdk_pixbuf_get_from_window(IntPtr window, int x, int y, int width, int height)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.gdk_pixbuf_get_from_window(window, x, y, width, height);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.gdk_pixbuf_get_from_window(window, x, y, width, height);
			else
				return NMWindows.gdk_pixbuf_get_from_window(window, x, y, width, height);
		}

		public static void gdk_window_move_to_rect(IntPtr window, ref GdkRect rect, Gravity rect_anchor, Gravity window_anchor, AnchorHint anchor_hints, int rect_anchor_dx, int rect_anchor_dy)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.gdk_window_move_to_rect(window, ref rect, rect_anchor, window_anchor, anchor_hints, rect_anchor_dx, rect_anchor_dy);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.gdk_window_move_to_rect(window, ref rect, rect_anchor, window_anchor, anchor_hints, rect_anchor_dx, rect_anchor_dy);
			else
				NMWindows.gdk_window_move_to_rect(window, ref rect, rect_anchor, window_anchor, anchor_hints, rect_anchor_dx, rect_anchor_dy);
		}

		public static bool pango_font_has_char(IntPtr font, int wc)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.pango_font_has_char(font, wc);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.pango_font_has_char(font, wc);
			else
				return NMWindows.pango_font_has_char(font, wc);
		}

		public static IntPtr pango_context_load_font(IntPtr context, IntPtr description)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.pango_context_load_font(context, description);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.pango_context_load_font(context, description);
			else
				return NMWindows.pango_context_load_font(context, description);
		}

		public static IntPtr pango_font_describe(IntPtr font)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.pango_font_describe(font);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.pango_font_describe(font);
			else
				return NMWindows.pango_font_describe(font);
		}

		public static IntPtr pango_cairo_font_map_new()
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.pango_cairo_font_map_new();
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.pango_cairo_font_map_new();
			else
				return NMWindows.pango_cairo_font_map_new();
		}

		public static void pango_cairo_font_map_set_default(IntPtr fontMap)
		{
			if (EtoEnvironment.Platform.IsLinux)
				NMLinux.pango_cairo_font_map_set_default(fontMap);
			else if (EtoEnvironment.Platform.IsMac)
				NMMac.pango_cairo_font_map_set_default(fontMap);
			else
				NMWindows.pango_cairo_font_map_set_default(fontMap);
		}

		public static IntPtr pango_fc_font_description_from_pattern(IntPtr fcpattern, bool includeSize)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.pango_fc_font_description_from_pattern(fcpattern, includeSize);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.pango_fc_font_description_from_pattern(fcpattern, includeSize);
			else
				return NMWindows.pango_fc_font_description_from_pattern(fcpattern, includeSize);
		}

		public static IntPtr pango_fc_font_get_pattern(IntPtr font)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.pango_fc_font_get_pattern(font);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.pango_fc_font_get_pattern(font);
			else
				return NMWindows.pango_fc_font_get_pattern(font);
		}

		public static bool FcInit()
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.FcInit();
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.FcInit();
			else
				return NMWindows.FcInit();
		}

		public static IntPtr FcConfigGetCurrent()
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.FcConfigGetCurrent();
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.FcConfigGetCurrent();
			else
				return NMWindows.FcConfigGetCurrent();
		}

		public static bool FcConfigAppFontAddFile(IntPtr fc, string fileName)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.FcConfigAppFontAddFile(fc, fileName);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.FcConfigAppFontAddFile(fc, fileName);
			else
				return NMWindows.FcConfigAppFontAddFile(fc, fileName);
		}

		public static IntPtr FcConfigGetFonts(IntPtr fc, FcSetName setName)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.FcConfigGetFonts(fc, setName);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.FcConfigGetFonts(fc, setName);
			else
				return NMWindows.FcConfigGetFonts(fc, setName);
		}

		public static int FcPatternGetString(IntPtr p, string objectname, int n, out IntPtr s)
		{
			if (EtoEnvironment.Platform.IsLinux)
				return NMLinux.FcPatternGetString(p, objectname, n, out s);
			else if (EtoEnvironment.Platform.IsMac)
				return NMMac.FcPatternGetString(p, objectname, n, out s);
			else
				return NMWindows.FcPatternGetString(p, objectname, n, out s);
		}
	}
}
