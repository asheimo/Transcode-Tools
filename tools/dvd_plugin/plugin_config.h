/* What VLC's own configure would define for its DVD plugin, and nothing
   more. build.sh includes it ahead of VLC's source. */
#ifndef PLUGIN_CONFIG_H
#define PLUGIN_CONFIG_H

#include <winsock2.h>
#include <ws2tcpip.h>

/* No translation: messages stay in English. */
#define _(text)  (text)
#define N_(text) (text)

/* vlc_threads.h calls poll(), which Windows names WSAPoll(). */
static inline int poll(struct pollfd *fds, unsigned count, int timeout)
{
    return WSAPoll(fds, count, timeout);
}

#endif
