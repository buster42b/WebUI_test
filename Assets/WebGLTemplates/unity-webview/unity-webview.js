var unityWebView =
{
    loaded: [],

    init : function (name) {
        $containers = $('.webviewContainer');
        if ($containers.length === 0) {
            $('<div style="position: absolute; left: 0px; width: 100%; height: 100%; top: 0px; pointer-events: none;"><div class="webviewContainer" style="overflow: hidden; position: relative; width: 100%; height: 100%; z-index: 1;"></div></div>')
                .appendTo($('#gameContainer'));
        }
        var $last = $('.webviewContainer:last');
        var clonedTop = parseInt($last.css('top')) - 100;
        var $clone = $last.clone().insertAfter($last).css('top', clonedTop + '%');
        var $iframe =
            $('<iframe style="position:relative; width:100%; height:100%; border-style:none; display:none; pointer-events:auto;" allowfullscreen></iframe>')
            .attr('id', 'webview_' + name)
            .attr('name', name)
            .appendTo($last)
            .on('load', function () {
                $(this).attr('loaded', 'true');
                var contents = $(this).contents();
                var w = $(this)[0].contentWindow;
                
                // Handle unity: protocol links
                contents.find('a').click(function (e) {
                    var href = $.trim($(this).attr('href'));
                    if (href.substr(0, 6) === 'unity:') {
                        unityInstance.SendMessage(name, "CallFromJS", href.substring(6, href.length));
                        e.preventDefault();
                    }
                });

                // Handle unity: protocol forms
                contents.find('form').submit(function (e) {
                    $this = $(this);
                    var action = $.trim($this.attr('action'));
                    if (action.substr(0, 6) === 'unity:') {
                        var message = action.substring(6, action.length);
                        if ($this.attr('method').toLowerCase() == 'get') {
                            message += '?' + $this.serialize();
                        }
                        unityInstance.SendMessage(name, "CallFromJS", message);
                        e.preventDefault();
                    }
                    return true;
                });

                // Notify Unity of successful load
                unityInstance.SendMessage(name, "OnPageLoaded", w.location.href);
            })
            .on('error', function() {
                // Notify Unity of load error
                unityInstance.SendMessage(name, "OnPageError", "Failed to load page");
            });
    },

    sendMessage: function (name, message) {
        unityInstance.SendMessage(name, "CallFromJS", message);
    },

    setMargins: function (name, left, top, right, bottom) {
        var container = $('#gameContainer');
        var r = window.devicePixelRatio || 1;
        var w0 = container.width();
        var h0 = container.height();

        var lp = (left / w0) * 100;
        var tp = (top / h0) * 100;
        var wp = ((w0 - left - right) / w0) * 100;
        var hp = ((h0 - top - bottom) / h0) * 100;

        this.iframe(name)
            .css('left', lp + '%')
            .css('top', tp + '%')
            .css('width', wp + '%')
            .css('height', hp + '%');
    },

    setVisibility: function (name, visible) {
        if (visible)
            this.iframe(name).show();
        else
            this.iframe(name).hide();
    },

    loadURL: function(name, url) {
        var iframe = this.iframe(name);
        if (iframe.length > 0) {
            iframe.attr('loaded', 'false')[0].contentWindow.location.replace(url);
        }
    },

    evaluateJS: function (name, js) {
        var $iframe = this.iframe(name);
        if ($iframe.length > 0) {
            if ($iframe.attr('loaded') === 'true') {
                try {
                    $iframe[0].contentWindow.eval(js);
                } catch (e) {
                    console.error("JavaScript execution error:", e);
                    unityInstance.SendMessage(name, "OnPageError", "JavaScript execution error: " + e.message);
                }
            } else {
                $iframe.on('load', function(){
                    try {
                        $(this)[0].contentWindow.eval(js);
                    } catch (e) {
                        console.error("JavaScript execution error:", e);
                        unityInstance.SendMessage(name, "OnPageError", "JavaScript execution error: " + e.message);
                    }
                });
            }
        }
    },

    destroy: function (name) {
        this.iframe(name).parent().parent().remove();
    },

    iframe: function (name) {
        return $('#webview_' + name);
    },

    // Additional helper methods
    getURL: function(name) {
        var iframe = this.iframe(name);
        if (iframe.length > 0 && iframe.attr('loaded') === 'true') {
            return iframe[0].contentWindow.location.href;
        }
        return null;
    },

    isLoaded: function(name) {
        return this.iframe(name).attr('loaded') === 'true';
    },

    reload: function(name) {
        var iframe = this.iframe(name);
        if (iframe.length > 0) {
            iframe[0].contentWindow.location.reload();
        }
    },

    goBack: function(name) {
        var iframe = this.iframe(name);
        if (iframe.length > 0 && iframe.attr('loaded') === 'true') {
            iframe[0].contentWindow.history.back();
        }
    },

    goForward: function(name) {
        var iframe = this.iframe(name);
        if (iframe.length > 0 && iframe.attr('loaded') === 'true') {
            iframe[0].contentWindow.history.forward();
        }
    },

    setZIndex: function(name, zIndex) {
        this.iframe(name).css('z-index', zIndex);
    },

    setOpacity: function(name, opacity) {
        this.iframe(name).css('opacity', opacity);
    },

    // Event handlers for Unity communication
    onLoadComplete: function(name, callback) {
        // This method is called from Unity to set up load complete callback
        // The actual callback is handled in the iframe's load event
    },

    onError: function(name, callback) {
        // This method is called from Unity to set up error callback
        // The actual callback is handled in the iframe's error event
    }
};
